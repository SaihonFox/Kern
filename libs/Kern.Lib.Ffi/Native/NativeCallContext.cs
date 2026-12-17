using System.Runtime.InteropServices;
using Kern.Bytecode;
using Kern.Runtime.Threading;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Lib.Ffi.Native;

/// <summary>
/// Состояние одного FFI-вызова: временные буферы, ячейки по ссылке, массивы и
/// обратные вызовы. Всё освобождается после возврата из C-функции.
/// </summary>
internal sealed class NativeCallContext(Interpreter? interpreter)
{
	private readonly List<nint> _allocations = [];
	private readonly List<CallbackState> _leases = [];
	private readonly List<Delegate> _callbacks = [];
	private readonly List<CallbackState> _callbackStates = [];
	private readonly Dictionary<KernShared, NativeReference> _references =
		new(ReferenceEqualityComparer.Instance);
	private readonly List<StructReference> _structs = [];
	private readonly List<ArrayReference> _arrays = [];

	public Interpreter? Interpreter { get; } = interpreter;

	public object MarshalArgument(KValue value, NativeParameter parameter)
	{
		if (parameter.ByReference)
		{
			if (parameter.Type.Kind == NativeKind.Struct)
				return MarshalStructReference(value, parameter.Type.Structure!);

			if (value.Ref is not KNativeBox { Value: KernShared cell })
				throw new KernPanic("ffi: аргумент по ссылке требует shared<T>");
			if (!_references.TryGetValue(cell, out NativeReference reference))
			{
				reference = NativeReference.Create(cell.Value, parameter.Type.Kind, _allocations);
				_references.Add(cell, reference);
			}
			else if (reference.Kind != parameter.Type.Kind)
			{
				throw new KernPanic("ffi: одна ячейка передана с разными типами по ссылке");
			}
			return reference.Address;
		}

		return parameter.Type.Kind switch
		{
			NativeKind.Array => MarshalArray(value, parameter.Type),
			NativeKind.Callback => MarshalCallback(value, parameter.Type.CallbackSignature!),
			_ => NativeMarshal.ToNative(value, parameter.Type, _allocations),
		};
	}

	public void ThrowCallbackError()
	{
		foreach (CallbackState state in _callbackStates)
			state.Check();
	}

	public void WriteBack()
	{
		foreach (var (cell, reference) in _references)
			cell.Value = reference.Read();

		foreach (StructReference item in _structs)
			item.Layout.UpdateFrom(item.Pointer, item.Original);

		foreach (ArrayReference item in _arrays)
		{
			NativeType element = item.Type.Element!;
			int size = element.SizeOf();
			for (var index = 0; index < item.Count; index++)
			{
				nint pointer = Offset(item.Pointer, index * size);
				KValue original = NativeSequence.Get(item.Original, index);
				KValue updated = element.Kind == NativeKind.Struct
					? element.Structure!.UpdateFrom(pointer, original)
					: NativeMarshal.ReadElement(pointer, element);
				NativeSequence.Set(item.Original, index, updated);
			}
		}
	}

	public void Dispose()
	{
		foreach (nint pointer in _allocations)
			Marshal.FreeHGlobal(pointer);
		_allocations.Clear();
		_callbacks.Clear();
		foreach (var state in _leases) state.Release();
		_leases.Clear();
	}

	private object MarshalStructReference(KValue value, KernNativeStruct layout)
	{
		if (value.Ref is KObject instance && instance.IsImmutable)
			throw new KernPanic(
				$"ffi: параметр *{layout.Name} требует изменяемый dict или type");
		nint pointer = Allocate(layout.Size);
		layout.WriteTo(pointer, value);
		_structs.Add(new StructReference(layout, pointer, value));
		return pointer;
	}

	private object MarshalArray(KValue value, NativeType type)
	{
		int count = NativeSequence.RequireCount(value, "аргумент массива");
		if (count == 0)
			return (nint)0;
		NativeType element = type.Element!;
		int size = element.SizeOf();
		if (size <= 0)
			throw new KernPanic($"ffi: массив типа '{type.Describe()}' имеет нулевой размер элемента");
		nint pointer = Allocate(checked(size * count));
		for (var index = 0; index < count; index++)
			NativeMarshal.WriteElement(
				Offset(pointer, index * size),
				element,
				NativeSequence.Get(value, index));
		_arrays.Add(new ArrayReference(type, pointer, value, count));
		return pointer;
	}

	private object MarshalCallback(KValue value, NativeSignature signature)
	{
		if (value.Ref is KNativeBox { Value: KernNativeCallback handle })
		{
			if (handle.Signature != signature.ToString())
				throw new KernPanic($"ffi: ожидается callback {signature}, получен {handle.Signature}");
			handle.State.Acquire();
			_leases.Add(handle.State);
			handle.State.Check();
			_callbackStates.Add(handle.State);
			return handle.Pointer;
		}

		if (value.Ref is not (KClosure or FunctionDef or KClrDelegate))
			throw new KernPanic(
				$"ffi: обратный вызов ожидает функцию, получено {value.TypeName}");
		Interpreter interpreter = this.Interpreter
			?? throw new KernPanic("ffi: обратный вызов требует интерпретатор VM");
		var state = new CallbackState(interpreter, value, signature);
		(Delegate callback, nint pointer) = NativeCallbackFactory.Create(state, signature);
		_callbacks.Add(callback);
		_callbackStates.Add(state);
		return pointer;
	}

	private nint Allocate(int size)
	{
		if (size <= 0)
			throw new KernPanic("ffi: нулевой размер временного буфера");
		nint pointer = Marshal.AllocHGlobal(size);
		_allocations.Add(pointer);
		return pointer;
	}

	private static nint Offset(nint pointer, int offset) =>
		(nint)((long)pointer + offset);

	private sealed record StructReference(
		KernNativeStruct Layout,
		nint Pointer,
		KValue Original);

	private sealed record ArrayReference(
		NativeType Type,
		nint Pointer,
		KValue Original,
		int Count);
}
