using System.Reflection;
using System.Text;
using Kern.Binding.Catalog;
using Kern.Binding.Values;

namespace Kern.Cli.Build;

internal static partial class NativeCompiler
{
	private static string ClrName(Type type)
	{
		if (type.IsArray && type.GetArrayRank() == 1) return ClrName(type.GetElementType()!) + "[]";
		string name = (type.FullName ?? "").Split('`')[0].Replace('+', '.');
		if (name.Length == 0 || !name.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '.'))
			throw new ArgumentException("Неверное имя CLR-типа");
		return "global::" + name + (!type.IsGenericType ? "" :
			"<" + string.Join(", ", type.GetGenericArguments().Select(ClrName)) + ">");
	}

	/// <summary>Связывает вызов, включая временные переменные ref/out, до запуска NativeAOT.</summary>
	private static string? DirectCall(MethodBase target)
	{
		var owner = ClrName(target.DeclaringType!);
		var instance = target is MethodInfo { IsStatic: false };
		var receiver = instance ? $"KMarshal.To<{owner}>(args[0])" : owner;
		List<string> parameters = [];
		var before = new StringBuilder();
		var after = new StringBuilder();
		var conversions = new DirectConversions();
		int index = instance ? 1 : 0;
		foreach (var parameter in target.GetParameters())
		{
			int slot = index++;
			string arg = $"args[{slot}]";
			Type type = parameter.ParameterType;
			if (type.IsPointer || type.IsByRefLike)
				return null;
			if (!type.IsByRef)
			{
				parameters.Add(conversions.ToClr(type, arg, "vm"));
				continue;
			}

			Type element = type.GetElementType()!;
			string name = ClrName(element);
			string cell = $"cell{slot}";
			string local = $"value{slot}";
			before.Append($"if ({arg}.Ref is not IValueCell {cell}) throw new global::Kern.Vm.Execution.KernPanic(\"Для ref/out нужна изменяемая ячейка\"); ");
			if (parameter.IsOut)
				before.Append($"{name} {local}; ");
			else
			{
				string initial = $"initial{slot}";
				string converted = conversions.ToClr(element, initial, "vm");
				before.Append($"var {initial} = {cell}.Get(); ");
				before.Append($"{name} {local} = {initial}.Kind is ValueKind.None or ValueKind.Void or ValueKind.Nil ? default! : {converted}; ");
			}
			parameters.Add((parameter.IsOut ? "out " : parameter.IsIn ? "in " : "ref ") + local);
			if (!parameter.IsIn || parameter.IsOut)
				after.Append($"{cell}.Set({conversions.FromClr(element, local)}); ");
		}

		string args = string.Join(", ", parameters);
		string? call = target is ConstructorInfo
			? $"new {owner}({args})"
			: MethodCall((MethodInfo)target, receiver, parameters, args);
		if (call is null)
			return null;
		Type result = target is MethodInfo method ? method.ReturnType : target.DeclaringType!;
		if (result == typeof(void))
			return $"{before}{call}; {after}return KValue.Void;";
		if (result.IsByRef || result.IsPointer || result.IsByRefLike)
			return null;
		string convertedResult = target is ConstructorInfo ? "KMarshal.FromHandle(result)" : conversions.FromClr(result, "result");
		return $"{before}var result = {call}; {after}return {convertedResult};";
	}

	private static string? MethodCall(MethodInfo method, string receiver, List<string> parameters, string args)
	{
		if (!method.Name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_'))
			return null;
		if (method.IsSpecialName)
		{
			if (method.Name.StartsWith("get_", StringComparison.Ordinal) && parameters.Count == 0)
				return receiver + ".@" + method.Name[4..];
			if (method.Name.StartsWith("set_", StringComparison.Ordinal) && parameters.Count == 1)
				return receiver + ".@" + method.Name[4..] + " = " + args;
			return null;
		}
		string generic = !method.IsGenericMethod ? "" :
			"<" + string.Join(", ", method.GetGenericArguments().Select(ClrName)) + ">";
		return $"{receiver}.@{method.Name}{generic}({args})";
	}

	/// <summary>Делегаты обоих направлений вызываются строго типизированным кодом без DynamicInvoke.</summary>
	private sealed class DirectConversions
	{
		private int _id;

		private static bool IsWrapper(Type type) => type.IsGenericType &&
			type.GetGenericTypeDefinition() is { } definition &&
			(definition == typeof(KList<>) || definition == typeof(KDict<,>) || definition == typeof(KArray<>));

		private MethodInfo InvokeMethod(Type type)
		{
			if (++_id > 128 || type.GetMethod("Invoke") is not { } invoke ||
				invoke.GetParameters().Any(p => p.ParameterType.IsByRef || p.ParameterType.IsPointer || p.ParameterType.IsByRefLike))
				throw new ArgumentException($"Неподдерживаемая сигнатура делегата {type.Name}");
			return invoke;
		}

		public string ToClr(Type type, string value, string vm)
		{
			string name = ClrName(type);
			if (IsWrapper(type))
				return $"new {name}({value})";
			if (!type.IsAssignableTo(typeof(Delegate)))
				return $"KMarshal.To<{name}>({value})";

			var invoke = InvokeMethod(type);
			int id = _id;
			var parameters = invoke.GetParameters();
			var names = parameters.Select((_, i) => $"input{id}_{i}").ToArray();
			var inputs = string.Concat(parameters.Select((p, i) => ", " + FromClr(p.ParameterType, names[i])));
			string call = $"{vm}.RunValue({value}{inputs})";
			string body = invoke.ReturnType == typeof(void) ? call + ";" :
				$"var output{id} = {call}; return {ToClr(invoke.ReturnType, $"output{id}", vm)};";
			// При обратной передаче сохраняем объект делегата и его идентичность.
			return $"({value}.Ref is KClrDelegate {{ Value: {name} existing{id} }} ? existing{id} : " +
				$"new {name}(({string.Join(", ", names)}) => {{ {body} }}))";
		}

		public string FromClr(Type type, string value)
		{
			if (IsWrapper(type))
				return $"{value}.Value";
			if (!type.IsAssignableTo(typeof(Delegate)))
				return DotnetCatalog.IsImportedClr(type) ? $"KMarshal.FromHandle({value})" : $"KMarshal.FromReturn({value})";

			var invoke = InvokeMethod(type);
			int id = _id;
			var parameters = invoke.GetParameters();
			string vm = $"current{id}", args = $"arguments{id}";
			var inputs = parameters.Select((p, i) => ToClr(p.ParameterType, $"{args}[{i}]", vm));
			string call = $"{value}({string.Join(", ", inputs)})";
			string body = invoke.ReturnType == typeof(void) ? $"{call}; return KValue.Void;" :
				$"var returned{id} = {call}; return {FromClr(invoke.ReturnType, $"returned{id}")};";
			return $"({value} is null ? KValue.Nil : KValue.Obj(new KClrDelegate({value}, ({vm}, {args}) => {{ " +
				$"if ({args}.Length != {parameters.Length}) throw new global::Kern.Vm.Execution.KernPanic(\"Неверное число аргументов делегата\"); {body} }})))";
		}
	}
}
