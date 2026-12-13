using Kern.Binding.Attributes;
using Kern.Binding.Values;
using Kern.Bytecode;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Lib.Db.Orm;

[KernType("orm_query", GenericArity = 1)]
public static class OrmQueryApi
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

	/// <summary>Сравнение поля с литералом или захваченным значением. Тело функции не выполняется.</summary>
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
		// Только точные схемы стека. Вызовы, переходы и произвольная арифметика отклоняются.
		int[] code = function.Code;
		if (function.ParamCount != 1 || code.Length < 7 ||
			(OpCode)code[0] != OpCode.LoadLocal || code[1] != 0 ||
			(OpCode)code[2] != OpCode.LoadField || (OpCode)code[^1] != OpCode.Ret)
			throw Unsupported();
		string comparison = (OpCode)code[^2] switch
		{
			OpCode.Eq => "=",
			OpCode.Ne => "!=",
			OpCode.Lt => "<",
			OpCode.Le => "<=",
			OpCode.Gt => ">",
			OpCode.Ge => ">=",
			_ => throw Unsupported()
		};
		var value = Operand(interpreter, code.AsSpan(4, code.Length - 6), predicate.Ref as KClosure);
		return query.Where(query.Table.ColumnName(code[3]), comparison, value).Box();
	}

	private static KernPanic Unsupported() =>
		new("orm.query: ожидается простое сравнение поля с литералом или переменной, например fun(user u) -> bool u.age >= 18");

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
