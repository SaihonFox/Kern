using Kern.Bytecode;
using Kern.Vm.Types;

namespace Kern.Cli.Build;

internal static partial class NativeCompiler
{
	/// <summary>Типы кадра передаются через CallGeneric и замыкания так же, как в интерпретаторе.</summary>
	private sealed class Specializations(KbcModule module)
	{
		private readonly TypeFactory _factory = new(module);
		private readonly Dictionary<int, Dictionary<string, KType[]>> _calls = [];
		private readonly Dictionary<int, Dictionary<string, KType[]>> _owners = [];
		private readonly Dictionary<int, Dictionary<string, KType[]>> _frames = [];
		private readonly Queue<(int Function, KType[] Types)> _pending = new();
		private readonly Dictionary<int, List<Edge>> _edges = [];
		private readonly HashSet<Edge> _unresolved = [];
		private sealed record Edge(int Caller, int Offset, OpCode Op, int Target, int List);

		public IEnumerable<KType[]> For(int function) =>
			_calls.TryGetValue(function, out var calls) ? calls.Values : [];

		public bool Collect(out string? reason)
		{
			reason = null;
			try
			{
				for (int i = 0; i < module.FunctionPool.Count; i++)
				{
					var code = module.FunctionPool[i].Code;
					for (int pc = 0; pc < code.Length;)
					{
						var op = (OpCode)code[pc];
						if (op is OpCode.Call or OpCode.CallVirtual or OpCode.CallBase or OpCode.TailCall
							or OpCode.CallGeneric or OpCode.CallVirtualGeneric or OpCode.MakeFunc or OpCode.MakeClosure
							or OpCode.NewObjectGeneric)
						{
							int target = code[pc + 1];
							int list = op switch
							{
								OpCode.NewObjectGeneric => code[pc + 2],
								OpCode.CallGeneric or OpCode.CallVirtualGeneric => code[pc + 3],
								_ => module.FunctionPool[target].NativeTypeArgs
							};
							if (!_edges.TryGetValue(i, out var edges))
								_edges[i] = edges = [];
							edges.Add(new Edge(i, pc, op, target, list));
						}
						pc += 1 + OpCodeInfo.OperandCount(op);
					}
				}

				// Не раскрываем рекурсивные специализации, которые не ведут к CLR.
				HashSet<int> relevant = [];
				bool changed;
				do
				{
					changed = false;
					foreach (var (caller, edges) in _edges)
						if (!relevant.Contains(caller) && edges.Any(e => e.Op == OpCode.NewObjectGeneric
							? relevant.Any(index => module.FunctionPool[index].OwnerType == e.Target)
							: relevant.Contains(e.Target) || module.FunctionPool[e.Target].NativeKey?.StartsWith("dotnet:", StringComparison.Ordinal) == true))
							changed |= relevant.Add(caller);
				} while (changed);
				foreach (int i in relevant)
					_pending.Enqueue((i, []));
				while (_pending.TryDequeue(out var item))
				{
					if (!relevant.Contains(item.Function))
						continue;
					foreach (var edge in _edges[item.Function])
					{
						if (edge.Op != OpCode.NewObjectGeneric && !relevant.Contains(edge.Target) &&
							module.FunctionPool[edge.Target].NativeKey?.StartsWith("dotnet:", StringComparison.Ordinal) != true)
							continue;
						Visit(edge, item.Types);
					}
				}

				if (_unresolved.FirstOrDefault() is { } unknown)
				{
					reason = $"NativeAOT: неизвестны аргументы типа в {module.FunctionPool[unknown.Caller].Name}, смещение {unknown.Offset}";
					return false;
				}
				return true;
			}
			catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
			{
				reason = "NativeAOT: не удалось определить специализации CLR: " + ex.Message;
				return false;
			}
		}

		private void Visit(Edge edge, KType[] context)
		{
			KType[] types;
			try
			{
				types = edge.Op == OpCode.MakeClosure ? context : edge.List < 0 ? [] :
					[.. module.TypeSigListPool[edge.List].Select(id => _factory.FromSig(module.TypeSigPool[id], context))];
			}
			catch (InvalidOperationException) when (context.Length == 0)
			{
				// Первичный обход не знает T. Вернёмся сюда с типами вызывающего кода.
				_unresolved.Add(edge);
				return;
			}
			_unresolved.Remove(edge);
			if (edge.Op == OpCode.NewObjectGeneric)
			{
				if (Add(_owners, edge.Target, types))
					foreach (var (index, calls) in _calls)
						if (Owner(index) == edge.Target)
							foreach (var args in calls.Values)
								Frame(index, [.. args, .. types]);
				return;
			}
			if (!Add(_calls, edge.Target, types) || module.FunctionPool[edge.Target].IsNative)
				return;
			int owner = Owner(edge.Target);
			if (owner < 0)
				Frame(edge.Target, types);
			else if (_owners.TryGetValue(owner, out var instances))
				foreach (var args in instances.Values)
					Frame(edge.Target, [.. types, .. args]);
		}

		private int Owner(int index)
		{
			var fn = module.FunctionPool[index];
			return fn.OwnerType >= 0 && (fn.Flags & MemberFlags.Static) == 0 &&
				module.TypePool[fn.OwnerType].GenericParams.Count > 0 ? fn.OwnerType : -1;
		}

		private void Frame(int index, KType[] types)
		{
			if (types.Length > 0 && Add(_frames, index, types))
				_pending.Enqueue((index, types));
		}

		private static bool Add(Dictionary<int, Dictionary<string, KType[]>> map, int index, KType[] types)
		{
			if (!map.TryGetValue(index, out var entries))
				map[index] = entries = new(StringComparer.Ordinal);
			var key = string.Join("|", types.Select(t => t.Canonical));
			if (entries.ContainsKey(key))
				return false;
			if (entries.Count >= 256 || key.Length > 8192)
				throw new InvalidOperationException("слишком много специализаций или рекурсивный рост типа");
			entries.Add(key, types);
			return true;
		}
	}
}
