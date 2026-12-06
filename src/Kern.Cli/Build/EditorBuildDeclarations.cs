using Kern.Compiler.Lexing;
using Kern.Compiler.Syntax;

namespace Kern.Cli.Build;

/// <summary>Читает литеральные пути и зависимости из build.kern без выполнения сценария.</summary>
internal static class EditorBuildDeclarations
{
	public static BuildSession? Read(string root, string source)
	{
		var build = Parser.Parse(source).Tree.Declarations.OfType<FunctionDeclaration>()
			.FirstOrDefault(function => function.Name == "build" && function.Parameters.Count == 1);
		if (build is null)
			return null;
		var calls = Calls(build.Body, build.Parameters[0].Name).ToArray();
		TargetModel[] targets = [.. calls.Where(call => call.Name == "target")
			.Select(call => ReadTarget(call.Arguments)).OfType<TargetModel>()];
		if (targets.Length == 0 || targets.Select(target => target.Name).Distinct(StringComparer.Ordinal).Count() != targets.Length)
			return null;
		return BuildSession.FromEditorDeclarations(new BuildModel
		{
			Root = root,
			Name = Path.GetFileName(root),
			Compiler = CompilerSettingsModel.Default,
			HasBuildFile = true,
			Targets = targets,
			LibPaths = [.. Values(calls, "lib_path")],
		});
	}

	private static TargetModel? ReadTarget(IReadOnlyList<ExpressionNode> arguments)
	{
		if (arguments is not [var name, LambdaExpression { Parameters: [var parameter], Body: BlockStatement body }] ||
			StringValue(name) is not { Length: > 0 } target)
			return null;
		var assignments = body.Statements.OfType<AssignmentStatement>()
			.Where(assignment => assignment.Operator == "=" &&
				Member(assignment.Target, parameter.Name) is not null).ToArray();
		ExpressionNode? Field(string name) =>
			assignments.LastOrDefault(assignment => Member(assignment.Target, parameter.Name) == name)?.Value;
		var calls = Calls(body, parameter.Name).ToArray();
		return new TargetModel
		{
			Name = target,
			Kind = StringValue(Field("kind")) ?? "app",
			Src = Strings(Field("src")) ?? ["src"],
			Deps = Strings(Field("deps")) ?? [],
			KbcPaths = [.. Values(calls, "kbc")],
			Libs = [.. Values(calls, "lib")],
			LibPaths = [.. Values(calls, "lib_path")],
		};
	}

	private static IEnumerable<(string Name, IReadOnlyList<ExpressionNode> Arguments)> Calls(BlockStatement body, string receiver)
	{
		foreach (var statement in body.Statements)
			if (statement is ExpressionStatement { Expression: CallExpression call } &&
				Member(call.Target, receiver) is { } member)
				yield return (member, call.Arguments);
	}

	private static string? Member(ExpressionNode expression, string receiver) =>
		expression is MemberAccessExpression { Target: IdentifierExpression name, IsConditional: false } member &&
		name.Name == receiver ? member.Member : null;

	private static IEnumerable<string> Values(
		IEnumerable<(string Name, IReadOnlyList<ExpressionNode> Arguments)> calls, string name) =>
		calls.Where(call => call.Name == name && call.Arguments.Count == 1)
			.Select(call => StringValue(call.Arguments[0])).OfType<string>();

	private static string[]? Strings(ExpressionNode? node)
	{
		if (node is not CollectionExpression list)
			return null;
		var values = list.Items.Select(StringValue).OfType<string>().ToArray();
		return values.Length == list.Items.Count ? values : null;
	}

	private static string? StringValue(ExpressionNode? node) =>
		node is StringLiteralExpression literal && StringLiteralText.TryDecode(literal.Text, out string value, out _)
			? value : null;
}
