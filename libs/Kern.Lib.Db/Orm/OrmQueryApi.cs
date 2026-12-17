using Kern.Binding.Attributes;
using Kern.Binding.Values;
using Kern.Bytecode;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Lib.Db.Orm;

[KernType("orm_query", GenericArity = 1)]
public static partial class OrmQueryApi
{
	private static OrmQuery Query(KNativeBox self) => (OrmQuery)self.Value;

	[KernMember]
	[KernReturn("orm_query<T>")]
	public static KValue Where(KNativeBox self, string field, KValue value) =>
		Query(self).Where(field, "=", value).Box();

	[KernMember]
	[KernReturn("orm_query<T>")]
	public static KValue Where(KNativeBox self, string field, string comparison, KValue value) =>
		Query(self).Where(field, comparison, value).Box();

	/// <summary>Логическое выражение из сравнений полей с литералами или захваченными значениями. Тело функции не выполняется.</summary>
	[KernMember]
	[KernReturn("orm_query<T>")]
	public static KValue Where(Interpreter interpreter, KNativeBox self, [KernParameterType("fun(T)->bool")] KValue predicate)
	{
		var query = Query(self);
		FunctionDef function = predicate.Ref switch
		{
			KClosure closure => closure.Function,
			FunctionDef definition => definition,
			_ => throw Unsupported()
		};
		int[] code = function.Code;
		if (function.ParamCount != 1 || code.Length is < 7 or > 4096 || (OpCode)code[^1] != OpCode.Ret)
			throw Unsupported();
		int pc = 0;
		var condition = ReadCondition(code.Length - 1, 0);
		return query.Append(condition, false).Box();

		// Восстанавливаем только точную схему короткого замыкания компилятора.
		// Не выполняем пользовательские инструкции и не следуем произвольным переходам.
		OrmQuery.Condition ReadCondition(int end, int depth)
		{
			if (depth > 64 || pc + 6 > end ||
				(OpCode)code[pc] != OpCode.LoadLocal || code[pc + 1] != 0 ||
				(OpCode)code[pc + 2] != OpCode.LoadField)
				throw Unsupported();
			string field = query.Table.ColumnName(code[pc + 3]);
			pc += 4;
			int start = pc;
			pc += 1 + OpCodeInfo.OperandCount((OpCode)code[pc]);
			if (pc < end && (OpCode)code[pc] is OpCode.ConvI32 or OpCode.ConvI64 or OpCode.ConvF64 or OpCode.LoadCell)
				pc++;
			if (pc >= end) throw Unsupported();
			KValue value = Operand(interpreter, code.AsSpan(start, pc - start), predicate.Ref as KClosure);
			string comparison = (OpCode)code[pc++] switch
			{
				OpCode.Eq => "=",
				OpCode.Ne => "!=",
				OpCode.Lt => "<",
				OpCode.Le => "<=",
				OpCode.Gt => ">",
				OpCode.Ge => ">=",
				_ => throw Unsupported()
			};
			var part = query.Comparison(field, comparison, value);
			while (pc < end)
			{
				var op = (OpCode)code[pc++];
				if (op == OpCode.Not)
				{
					part = new($"(NOT {part.Sql})", part.Args);
					continue;
				}
				if (op is not (OpCode.JmpIf or OpCode.JmpIfNot) || pc >= end)
					throw Unsupported();
				bool or = op == OpCode.JmpIf;
				int branch = code[pc++];
				if (branch < pc + 2 || branch >= end ||
					(OpCode)code[branch] != (or ? OpCode.PushTrue : OpCode.PushFalse) ||
					(OpCode)code[branch - 2] != OpCode.Jmp)
					throw Unsupported();
				// При -O2 переход на переход заменяется прямым переходом к той же цели.
				int target = branch + 1;
				while (target < code.Length - 1 && (OpCode)code[target] == OpCode.Jmp && code[target + 1] > target)
					target = code[target + 1];
				if (code[branch - 1] != branch + 1 && code[branch - 1] != target)
					throw Unsupported();
				var next = ReadCondition(branch - 2, depth + 1);
				pc = branch + 1;
				part = new($"({part.Sql} {(or ? "OR" : "AND")} {next.Sql})", [.. part.Args, .. next.Args]);
			}
			return part;
		}
	}

	private static KernPanic Unsupported() =>
		new("orm.query: ожидаются сравнения полей с литералами или переменными, связанные &&, || или !, например fun(user u) -> bool u.age >= 18");

	private static KValue Operand(Interpreter interpreter, ReadOnlySpan<int> code, KClosure? closure)
	{
		// Без оптимизации литерал может сопровождаться явным приведением к тому же типу.
		if (code.Length == 3 && (OpCode)code[0] == OpCode.PushI32 && (OpCode)code[2] == OpCode.ConvI32 ||
			code.Length == 4 && ((OpCode)code[0], (OpCode)code[3]) is (OpCode.PushI64, OpCode.ConvI64) or (OpCode.PushF64, OpCode.ConvF64))
			code = code[..^1];
		switch ((OpCode)code[0])
		{
			case OpCode.PushTrue when code.Length == 1: return KValue.Bool(true);
			case OpCode.PushFalse when code.Length == 1: return KValue.Bool(false);
			case OpCode.PushNil when code.Length == 1: return KValue.Nil;
			case OpCode.PushI32 when code.Length == 2: return KValue.I32(code[1]);
			case OpCode.PushI64 when code.Length == 3: return KValue.I64(((long)code[2] << 32) | (uint)code[1]);
			case OpCode.PushF64 when code.Length == 3:
				return KValue.F64(BitConverter.Int64BitsToDouble(((long)code[2] << 32) | (uint)code[1]));
			case OpCode.PushConst when code.Length == 2 && (uint)code[1] < (uint)interpreter.Module.ConstPool.Count:
				KConst constant = interpreter.Module.ConstPool[code[1]];
				return constant.Kind switch
				{
					KConstKind.Str => KValue.Str(constant.AsStr),
					KConstKind.Char => KValue.Char(constant.AsChar),
					KConstKind.I64 => KValue.I64(constant.AsI64),
					KConstKind.F64 => KValue.F64(constant.AsF64),
					KConstKind.Bool => KValue.Bool(constant.AsBool),
					KConstKind.Nil => KValue.Nil,
					_ => throw Unsupported()
				};
			case OpCode.LoadCapture when closure is not null && code.Length is 2 or 3 && (uint)code[1] < (uint)closure.Captures.Length:
				var value = closure.Captures[code[1]];
				if (code.Length == 2)
					return value;
				if ((OpCode)code[2] == OpCode.LoadCell && value.Ref is IValueCell cell)
					return cell.Get();
				break;
		}
		throw Unsupported();
	}

	[KernMember]
	[KernReturn("orm_query<T>")]
	public static KValue OrderBy(KNativeBox self, string field) => Query(self).OrderBy(field, false).Box();

	[KernMember]
	[KernReturn("orm_query<T>")]
	public static KValue OrderByDesc(KNativeBox self, string field) => Query(self).OrderBy(field, true).Box();

	[KernMember]
	[KernReturn("orm_query<T>")]
	public static KValue Limit(KNativeBox self, int count) => Query(self).Limit(count).Box();

	[KernMember]
	[KernReturn("orm_query<T>")]
	public static KValue Offset(KNativeBox self, int count) => Query(self).Offset(count).Box();

	[KernMember]
	[KernReturn("result<list<T>, str>")]
	public static KValue All(KNativeBox self) => Query(self).Read(false);

	[KernMember]
	[KernReturn("result<T?, str>")]
	public static KValue First(KNativeBox self) => Query(self).Read(true);

	[KernMember]
	[KernReturn("result<i64, str>")]
	public static KResult<long, string> Count(KNativeBox self) => Query(self).Count();
}
