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
	/// <summary>Возвращает все ошибки помеченных членов. Необязательные пустые ссылки пропускаются.</summary>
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

	private static bool IsRule(AttributeUse attribute) => attribute.Name is
		"required" or "email" or "url" or "length" or "range" or "positive" or "negative" or "not_empty" or "one_of" or "pattern";

	private static void Check(List<ValidationError> errors, string field, KValue value, IReadOnlyList<AttributeUse> rules)
	{
		foreach (var rule in rules)
		{
			if (!IsRule(rule) || (value.IsNilOrNone && rule.Name is not ("required" or "not_empty" or "one_of")))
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
				"not_empty" when Length(value) <= 0 => "Ожидается непустая строка или коллекция",
				"positive" when Compare(value, KConst.I64(0)) is not > 0 => "Значение должно быть положительным",
				"negative" when Compare(value, KConst.I64(0)) is not < 0 => "Значение должно быть отрицательным",
				"range" when Compare(value, args[0]) is not >= 0 || Compare(value, args[1]) is not <= 0 =>
					$"Значение должно быть от {AttributeInfoApi.ToValue(args[0])} до {AttributeInfoApi.ToValue(args[1])}",
				"length" when Length(value) < args[0].AsI64 || Length(value) > args[1].AsI64 =>
					$"Длина должна быть от {args[0].AsI64} до {args[1].AsI64}",
				"one_of" when !args.Any(arg => Matches(value, arg)) => "Значение вне допустимого списка",
				"pattern" => Pattern(text, args[0].AsStr),
				_ => null
			};
			if (error is not null)
				errors.Add(new ValidationError(field, rule.Name, error));
		}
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
