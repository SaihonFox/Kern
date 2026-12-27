using Kern.Compiler.Semantics.Declarations;
using Kern.Compiler.Semantics.Types;

namespace Kern.Lsp.Features;

internal static class CallableDisplay
{
	public static string Parameter(ParameterSymbol parameter)
	{
		string passing = parameter.Passing switch
		{
			ParameterPassing.In => "&",
			ParameterPassing.Ref => "*",
			_ => "",
		};
		string name = parameter.IsAutoInit ? "$" + parameter.Name : parameter.Name;
		string value = parameter.DefaultText is { } text
			? " = " + text.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ')
			: "";
		string prefix = parameter.IsNamed ? "#[named] " : "";
		if (parameter.Caller is { } caller)
			prefix += caller.Arguments is [var target] ? $"#[{caller.Name}({target})] " : $"#[{caller.Name}] ";
		return $"{prefix}{(parameter.IsVararg ? "..." : "")}{passing}{parameter.Type} {name}{value}";
	}

	public static string Signature(FunctionSymbol function, string? name = null, KernType? result = null,
		IReadOnlyList<string>? parameters = null)
	{
		string generics = function.GenericArity == 0 ? "" :
			$"<{string.Join(", ", function.GenericParameters.Select(parameter => parameter.Name))}>";
		var type = result ?? function.ReturnType;
		string returns = type is null || type == PrimitiveType.Void ? "" : $" -> {type}";
		return $"{name ?? function.Name}{generics}({string.Join(", ", parameters ?? function.Parameters.Select(Parameter).ToArray())}){returns}";
	}
}
