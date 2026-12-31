using System.Runtime.InteropServices;
using System.Text;
using Kern.Bytecode;
using Kern.Runtime.Time;
using Kern.Vm.Async;
using Kern.Vm.Execution;
using Kern.Vm.Types;
using Kern.Vm.Values;
using static Kern.Tiny.Std.Program;

namespace Kern.Tiny.Std;

/// <summary>Временные копии Value живут до конца одного вызова. Ссылки на замыкания могут жить дольше.</summary>
internal sealed unsafe class Bridge(nint access) : IDisposable
{
	// Номера операций и тегов согласованы с std_bridge.h и value.h.
	private enum Op
	{
		Tag, Bits, Data, Length, Count, Element, Identity, Copy, Destroy, Scalar, String, Container,
		Append, Assign, Replace, Handle, SetHandle, Invoke, Allocate, SchemaName, TypeCount, TypeArgument, Cache, WaitTask, Ready, Method, Next, AddType, TypeDescriptor, TimeScalar
	}

	private enum Tag
	{
		Unit = 17, Object, List, Array, Tuple, Func, Range, Duration = 26, Date, Task = 31, Dictionary = 35, Sequence, Type = 37, Native = 43
	}

	private static readonly object CallbackGate = new();
	private readonly List<nint> _owned = [];
	private readonly Dictionary<nint, KValue> _fromTiny = [];
	private readonly Dictionary<object, nint> _toTiny = new(ReferenceEqualityComparer.Instance);
	private readonly List<(nint Target, object Source, KValue[] Before)> _mutable = [];

	private long Access(Op op, nint target, long index = 0, nint pointer = 0) =>
		((delegate* unmanaged<Op, nint, long, nint, long>)access)(op, target, index, pointer);

	private nint Own(long address)
	{
		if (address == 0) throw new KernPanic("Не удалось получить значение из Tiny VM");
		_owned.Add((nint)address);
		return (nint)address;
	}

	public void Dispose()
	{
		foreach (var p in _owned) Access(Op.Destroy, p);
		_owned.Clear();
	}

	private static KType Resolve(string name, params KType[] args)
	{
		if (args.Length == 0 && name.Contains('<'))
		{
			var signature = Context.Module.TypeSigPool.Find(t => t.Canonical == name);
			if (signature != null) return Context.Types.FromSig(signature);
		}
		foreach (var k in Enum.GetValues<PrimKind>())
			if (k.ToKernName() == name) return Context.Types.Prim(k);
		if (args.Length != 0 && Enum.TryParse<BuiltinGenericKind>(name, true, out var kind) && Enum.IsDefined(kind))
			return Context.Types.Builtin(kind, args);
		var type = Context.Module.TypePool.Find(t => t.FullName == name || t.Name == name);
		return type == null ? Context.Types.Prim(PrimKind.Object) : Context.Types.Named(type, args);
	}

	internal KType[] TypeArguments(nint value)
	{
		var args = new KType[Access(Op.TypeCount, value)];
		for (int i = 0; i < args.Length; i++)
		{
			nint arg = Own(Access(Op.TypeArgument, value, i));
			args[i] = Resolve(ReadText(arg), TypeArguments(arg));
		}
		return args;
	}

	internal KValue[] ReadArguments(nint value, int depth = 0)
	{
		var args = new KValue[Access(Op.Count, value)];
		for (int i = 0; i < args.Length; i++)
			args[i] = Read(Own(Access(Op.Element, value, i)), depth + 1);
		return args;
	}

	private string ReadText(nint value) =>
		Marshal.PtrToStringUTF8((nint)Access(Op.Data, value), checked((int)Access(Op.Length, value)))!;

	private KValue Read(nint p, int depth)
	{
		if (depth > 128) throw new KernPanic("Слишком глубокая вложенность аргументов std");
		int tag = (int)Access(Op.Tag, p);
		long bits = Access(Op.Bits, p);
		if (tag < (int)ValueKind.Str) return new KValue((ValueKind)tag, bits);
		if (tag == (int)ValueKind.Str) return KValue.Str(ReadText(p));
		if ((Tag)tag == Tag.Duration) return KValue.Obj(new KNativeBox(new KernDuration(bits)) { NativeType = Resolve("duration") });
		if ((Tag)tag == Tag.Date) return KValue.Obj(new KNativeBox(new KernDateTime(DateTimeOffset.FromUnixTimeMilliseconds(bits).UtcDateTime))
			{ NativeType = Resolve("datetime") });
		nint identity = (nint)Access(Op.Identity, p);
		if (_fromTiny.TryGetValue(identity, out var prior)) return prior;
		object result;
		switch ((Tag)tag)
		{
			case Tag.Task:
				var task = new KTask();
				var pending = new Callback(access, OwnCopy(p));
				if (Access(Op.Ready, p) != 0) pending.Wait(task);
				else Task.Run(() => pending.Wait(task));
				result = task;
				break;
			case Tag.Native:
				result = GCHandle.FromIntPtr((nint)Access(Op.Handle, p)).Target!;
				break;
			case Tag.Func:
				// Повторное получение того же обработчика должно сохранять идентичность для -=.
				lock (CallbackGate)
				{
					nint cached = (nint)Access(Op.Handle, p);
					if (cached != 0 && GCHandle.FromIntPtr(cached).Target is KClrDelegate priorCallback)
						result = priorCallback;
					else
					{
						var fn = new Callback(access, OwnCopy(p));
						result = new KClrDelegate((Func<KValue[], KValue>)fn.Call, (_, a) => fn.Call(a));
						var weak = GCHandle.Alloc(result, GCHandleType.Weak);
						if (Access(Op.Cache, p, 0, GCHandle.ToIntPtr(weak)) == 0)
							throw new KernPanic("Не удалось сохранить обработчик события");
					}
				}
				break;
			case Tag.Sequence:
				result = new KNativeBox(new KSeq(new Callback(access, OwnCopy(p))));
				break;
			case Tag.Type:
				result = Resolve(Marshal.PtrToStringUTF8((nint)Access(Op.SchemaName, p)) ??
					throw new KernPanic("Нет описания типа Tiny VM"), TypeArguments(p));
				break;
			default:
				var items = ReadArguments(p, depth);
				var types = TypeArguments(p);
				result = (Tag)tag switch
				{
					Tag.Range => Interpreter.TinyRange(items),
					Tag.List => new KList(types.FirstOrDefault(), items),
					Tag.Array => new KArray(types.FirstOrDefault(), (KValue[])items.Clone()),
					Tag.Dictionary => DictionaryOf(items, types),
					Tag.Tuple => new KTuple([.. items.Select(_ => (KType)Context.Types.Prim(PrimKind.Object))], items),
					Tag.Unit or Tag.Object => new KObject(Context.Types.Named(Context.Module.TypePool[(int)bits], types), (KValue[])items.Clone()),
					_ => throw new KernPanic($"Аргумент Tiny VM с тегом {tag} не поддержан библиотекой"),
				};
				if ((Tag)tag is not (Tag.Tuple or Tag.Range)) _mutable.Add((p, result, items));
				break;
		}
		_toTiny[result] = p;
		return _fromTiny[identity] = KValue.Obj(result);
	}

	private nint OwnCopy(nint value)
	{
		nint copy = (nint)Access(Op.Copy, value);
		if (copy == 0) throw new KernPanic("Не удалось сохранить замыкание");
		return copy;
	}

	private static KDict DictionaryOf(KValue[] items, KType[] types)
	{
		var map = new KDict(types.ElementAtOrDefault(0), types.ElementAtOrDefault(1));
		for (int i = 0; i < items.Length; i += 2) map.Set(items[i], items[i + 1]);
		return map;
	}

	private static KValue[] Items(object source) => source switch
	{
		KList list => [.. list.Items],
		KArray array => array.Items.ToArray(),
		KTuple tuple => tuple.Items.ToArray(),
		KDict map => [.. map.Items.SelectMany(kv => new[] { kv.Key, kv.Value })],
		KObject obj => obj.Fields.ToArray(),
		_ => throw new KernPanic("Ожидалась коллекция или объект"),
	};

	internal void WriteBack()
	{
		foreach (var (target, source, before) in _mutable)
		{
			var after = Items(source);
			if (after.AsSpan().SequenceEqual(before)) continue;
			nint buffer = Own(Access(Op.Allocate, 0));
			WriteItems(buffer, Tag.Tuple, after, 0, 0);
			if (Access(Op.Replace, target, 0, buffer) == 0)
				throw new KernPanic("Запись в коллекцию отклонена Tiny VM");
		}
	}

	internal void WriteText(nint target, string text)
	{
		byte[] utf8 = Encoding.UTF8.GetBytes(text);
		fixed (byte* bytes = utf8)
			Access(Op.String, target, utf8.Length, (nint)bytes);
	}

	internal void Write(nint target, KValue value, int depth = 0)
	{
		if (depth > 128) throw new KernPanic("Слишком глубокая вложенность результата std");
		if (value.Kind == ValueKind.Str) WriteText(target, value.AsStr);
		else if (value.Kind != ValueKind.Ref) Access(Op.Scalar, target, (int)value.Kind, (nint)value.Bits);
		else if (_toTiny.TryGetValue(value.Ref!, out var original)) Access(Op.Assign, target, 0, original);
		else
		{
			switch (value.Ref)
			{
				case KNativeBox { Value: KernDuration duration }
					when Access(Op.TimeScalar, target, (int)Tag.Duration, (nint)duration.Milliseconds) != 0:
				case KNativeBox { Value: KernDateTime { Zone: null } date }
					when Access(Op.TimeScalar, target, (int)Tag.Date, (nint)new DateTimeOffset(date.Value).ToUnixTimeMilliseconds()) != 0:
					break;
				case KObject { Native: null } obj when Context.Module.TypePool.IndexOf(obj.Type.Definition) is int index && index >= 0:
					WriteItems(target, obj.IsUnit ? Tag.Unit : Tag.Object, Items(obj), depth, index);
					foreach (var argument in obj.Type.TypeArgs) AddType(target, argument);
					break;
				case KList or KArray or KDict or KTuple:
					Tag tag = value.Ref switch { KList => Tag.List, KArray => Tag.Array, KDict => Tag.Dictionary, _ => Tag.Tuple };
					WriteItems(target, tag, Items(value.Ref), depth, 0);
					if (value.Ref is KList { ElementType: { } e }) AddType(target, e);
					if (value.Ref is KArray { ElementType: { } a }) AddType(target, a);
					if (value.Ref is KDict { KeyType: { } k, ValueType: { } v })
					{
						AddType(target, k);
						AddType(target, v);
					}
					break;
				default:
					var handle = GCHandle.Alloc(value.Ref);
					if (Access(Op.SetHandle, target, 0, GCHandle.ToIntPtr(handle)) == 0)
					{
						throw new KernPanic("Не удалось вернуть объект std");
					}
					break;
			}
		}
	}

	private void AddType(nint target, KType type)
	{
		nint item = Own(Access(Op.Allocate, 0));
		int index = type is KClassType c ? Context.Module.TypePool.IndexOf(c.Definition) : -1;
		string name = type is KClassType named ? named.Definition.FullName :
			type is KBuiltinGenericType ? type.Canonical.Split('<')[0] : type.Canonical;
		byte[] utf8 = Encoding.UTF8.GetBytes(name);
		fixed (byte* bytes = utf8)
			Access(Op.TypeDescriptor, item, utf8.Length, (nint)bytes);
		KType[] arguments = type switch { KClassType t => t.TypeArgs, KBuiltinGenericType b => b.TypeArgs, _ => [] };
		foreach (var child in arguments) AddType(item, child);
		if (Access(Op.AddType, target, index, item) == 0) throw new KernPanic("Не удалось передать тип в Tiny VM");
	}

	private void WriteItems(nint target, Tag tag, KValue[] items, int depth, int type)
	{
		Access(Op.Container, target, (int)tag, type);
		nint item = Own(Access(Op.Allocate, 0));
		foreach (var value in items)
		{
			Write(item, value, depth + 1);
			if (Access(Op.Append, target, 0, item) == 0) throw new KernPanic("Не удалось вернуть элемент коллекции");
		}
	}

	internal KValue InvokeMethod(FunctionDef method, KValue[] args)
	{
		nint buffer = Own(Access(Op.Allocate, 0));
		WriteItems(buffer, Tag.Tuple, args, 0, 0);
		if (Access(Op.Method, 0, Context.Module.FunctionPool.IndexOf(method), buffer) == 0)
			throw new KernPanic(ReadText(buffer));
		return Read(buffer, 0);
	}

	private sealed class Callback(nint access, nint function) : ISeqSource
	{
		~Callback() => ((delegate* unmanaged<Op, nint, long, nint, long>)access)(Op.Destroy, function, 0, 0);

		public bool TryNext(out KValue value)
		{
			using var bridge = new Bridge(access);
			nint buffer = bridge.Own(bridge.Access(Op.Allocate, 0));
			long status = bridge.Access(Op.Next, function, 0, buffer);
			GC.KeepAlive(this);
			if (status == 0) throw new KernPanic(bridge.ReadText(buffer));
			value = status == 1 ? bridge.Read(buffer, 0) : KValue.None;
			return status == 1;
		}

		public void Wait(KTask task)
		{
			try
			{
				using var bridge = new Bridge(access);
				nint buffer = bridge.Own(bridge.Access(Op.Allocate, 0));
				if (bridge.Access(Op.WaitTask, function, 0, buffer) == 0)
					throw new KernPanic(bridge.ReadText(buffer));
				task.Complete(bridge.Read(buffer, 0));
			}
			catch (Exception ex)
			{
				task.Fail(ex as KernPanic ?? new KernPanic(ex.Message));
			}
			finally
			{
				GC.KeepAlive(this);
			}
		}

		public KValue Call(KValue[] args)
		{
			using var bridge = new Bridge(access);
			nint buffer = bridge.Own(bridge.Access(Op.Allocate, 0));
			bridge.WriteItems(buffer, Tag.Tuple, args, 0, 0);
			long ok = bridge.Access(Op.Invoke, function, 0, buffer);
			GC.KeepAlive(this);
			if (ok == 0) throw new KernPanic(bridge.ReadText(buffer));
			return bridge.Read(buffer, 0);
		}
	}
}
