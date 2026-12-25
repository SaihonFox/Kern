using System.Net.Mail;
using System.Text.RegularExpressions;
using Kern.Binding.Attributes;
using Kern.Bytecode;
using Kern.Runtime.Collections;
using Kern.Runtime.Numerics;
using Kern.Runtime.Reflection;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Validation;

[KernType("validation_error")]
public sealed record ValidationError(string Field, string Rule, string Message);

[KernType("validation_error")]
public static class ValidationErrorApi
{
	[KernProperty]
	public static string Field(KNativeBox self) => ((ValidationError)self.Value).Field;

	[KernProperty]
	public static string Rule(KNativeBox self) => ((ValidationError)self.Value).Rule;

	[KernProperty]
	public static string Message(KNativeBox self) => ((ValidationError)self.Value).Message;
}

[KernType("validation_result")]
public sealed record ValidationResult(IReadOnlyList<ValidationError> Errors);

[KernType("validation_result")]
public static class ValidationResultApi
{
	[KernProperty]
	[KernName("is_valid")]
	public static bool IsValid(KNativeBox self) => ((ValidationResult)self.Value).Errors.Count == 0;

	[KernProperty]
	[KernReturn("list<validation_error>")]
	public static KValue Errors(Interpreter interpreter, KNativeBox self)
	{
		var errors = ((ValidationResult)self.Value).Errors;
		return KValue.Obj(new KList(interpreter.Types.Prim(PrimKind.Object),
			[.. errors.Select(error => KValue.Obj(new KNativeBox(error)))]));
	}
}

/// <summary>Проверка экземпляров по атрибутам полей и свойств.</summary>
[KernModule("kern.validation")]
public static class ValidationApi
{
	/// <summary>Возвращает все ошибки помеченных членов. Диапазон длины требует строку или коллекцию.</summary>
	[KernMember]
	public static ValidationResult Validate(Interpreter interpreter, KValue value)
	{
		if (value.Ref is not KObject instance)
			throw new KernPanic("validate: нужен экземпляр type или unit");
		var errors = new List<ValidationError>();
		foreach (var field in instance.Type.Definition.Fields)
			if (!field.Flags.HasFlag(MemberFlags.Static) && field.Attributes.Count != 0)
				Check(errors, field.Name, instance.GetField(field.Slot), field.Attributes);

		foreach (var definition in TypeMembers.Layout(interpreter, instance.Type))
			foreach (var property in definition.Properties)
			{
				if (property.Flags.HasFlag(MemberFlags.Static) || !property.Attributes.Any(IsRule))
					continue;
				var info = new KNativeBox(new KernPropertyInfo(instance.Type, property));
				Check(errors, property.Name, PropertyInfoApi.Get(interpreter, info, value), property.Attributes);
			}

		return new ValidationResult(errors);
	}

	private static bool IsRule(AttributeUse attribute) => attribute.Name switch
	{
		// Старый байткод не должен незаметно пропускать удалённые проверки.
		"positive" or "negative" or "not_empty" => throw new KernPanic($"Атрибут {attribute.Name} удалён. Обновите правила и пересоберите модуль"),
		"required" or "email" or "url" or "length" or "range" or "one_of" or "pattern" => true,
		_ => false
	};

	private static void Check(List<ValidationError> errors, string field, KValue value, IReadOnlyList<AttributeUse> rules)
	{
		foreach (var rule in rules)
		{
			if (!IsRule(rule))
				continue;
			if (value.IsNilOrNone && rule.Name is not ("required" or "one_of") && !(rule.Name == "length" && rule.Args.Count > 2))
				continue;
			string? text = value.Ref as string;
			var args = rule.Args;
			string? error = rule.Name switch
			{
				"required" when value.IsNilOrNone || text is not null && string.IsNullOrWhiteSpace(text) =>
					"Обязательное поле",
				"email" when string.IsNullOrEmpty(text) || !MailAddress.TryCreate(text, out var address) ||
					address.Address != text => "Некорректный адрес электронной почты",
				"url" when !Uri.TryCreate(text, UriKind.Absolute, out var url) ||
					url.Scheme is not ("http" or "https") || url.Host.Length == 0 => "Ожидается абсолютный адрес HTTP или HTTPS",
				"range" or "length" => CheckBounds(value, rule),
				"one_of" when !args.Any(arg => Matches(value, arg)) => "Значение вне допустимого списка",
				"pattern" => Pattern(text, args[0].AsStr),
				_ => null
			};
			if (error is not null)
				errors.Add(new ValidationError(field, rule.Name, error));
		}
	}

	private static string? CheckBounds(KValue value, AttributeUse rule)
	{
		var args = rule.Args;
		bool length = rule.Name == "length";
		if (length)
		{
			int size = Length(value);
			if (size < 0)
				return "Ожидается строка или коллекция";
			value = KValue.I32(size);
		}
		var start = args[0];
		var end = args.Count == 2 ? args[1] : args[2];
		bool includeStart = args.Count != 6 || args[5].AsBool;
		bool includeEnd = args.Count == 2 || args[1].AsStr == "..=";
		string label = length ? "Длина" : "Значение";
		if (start.Kind != KConstKind.Nil && !(includeStart ? Compare(value, start) >= 0 : Compare(value, start) > 0))
			return $"{label}: ожидается {(includeStart ? ">=" : ">")} {AttributeInfoApi.ToValue(start)}";
		if (end.Kind != KConstKind.Nil && !(includeEnd ? Compare(value, end) <= 0 : Compare(value, end) < 0))
			return $"{label}: ожидается {(includeEnd ? "<=" : "<")} {AttributeInfoApi.ToValue(end)}";
		return null;
	}

	private static string? Pattern(string? text, string pattern)
	{
		try
		{
			return text is not null && System.Text.RegularExpressions.Regex.IsMatch(text, pattern, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200))
				? null : "Значение не соответствует шаблону";
		}
		catch (RegexMatchTimeoutException)
		{
			return "Истекло время проверки регулярного выражения";
		}
	}

	private static int Length(KValue value) => value.Ref switch
	{
		string text => text.Length,
		KList list => list.Count,
		KArray array => array.Length,
		KDict dict => dict.Count,
		KNativeBox { Value: IKernCollection collection } => collection.Count,
		_ => -1
	};

	private static bool Matches(KValue value, KConst arg) => arg.Kind is KConstKind.I64 or KConstKind.F64
		? Compare(value, arg) == 0
		: value.Equals(AttributeInfoApi.ToValue(arg));

	private static int? Compare(KValue value, KConst bound)
	{
		if (value.IsFloat)
			return double.IsFinite(value.AsF64)
				? value.AsF64.CompareTo(bound.Kind == KConstKind.I64 ? bound.AsI64 : bound.AsF64)
				: null;
		decimal number;
		if (value.IsInteger)
			number = value.IsUnsignedInteger ? (decimal)(ulong)value.Bits : value.Bits;
		else if (value.Ref is KNativeBox { Value: KernDecimal amount })
			number = amount.Value;
		else
			return null;
		if (bound.Kind == KConstKind.I64)
			return number.CompareTo((decimal)bound.AsI64);
		try { return number.CompareTo((decimal)bound.AsF64); }
		catch (OverflowException) { return bound.AsF64 < 0 ? 1 : -1; }
	}
}
