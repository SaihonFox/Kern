using Kern.Compiler.Semantics.Types;
using Kern.Compiler.Syntax;
using Kern.Core.Diagnostics;

namespace Kern.Compiler.Semantics.Declarations;

public sealed partial class DeclarationCollector
{
	private void ExpandPropertyAttributes(TypeSymbol owner, TypeParameterScope scope, List<FieldSymbol> fields,
		List<PropertySymbol> properties, List<FunctionSymbol> methods)
	{
		var memo = new Dictionary<string, AttributeNode>(StringComparer.Ordinal);
		for (int index = 0; index < properties.Count; index++)
		{
			var property = properties[index];
			if (property.Declaration is not PropertyMemberNode node)
				continue;
			var attrs = node.DeclaredAttributes.Where(a => a.Name is "memo" or "observable").ToArray();
			if (attrs.Length == 0)
				continue;
			var attr = attrs[0];
			if (attrs.Length != 1 || node.IsStatic || owner.IsValueType || owner.IsStatic)
			{
				PropertyError(attr, "Для свойства экземпляра type допустим один из атрибутов #[memo] и #[observable]");
				continue;
			}

			var expanded = attr.Name == "observable"
				? ExpandObservable(node, property, owner, scope, fields, attr)
				: ExpandMemo(node, property, owner, fields, properties, methods, attr);
			if (expanded is not null)
			{
				properties[index] = CollectProperty(expanded, owner, scope);
				if (attr.Name == "memo")
					memo[node.Name] = attr;
			}
		}
		if (memo.Count == 0)
			return;

		var active = new HashSet<string>(StringComparer.Ordinal);
		var checkedNames = new HashSet<string>(StringComparer.Ordinal);
		foreach (var name in memo.Keys)
			CheckCycle(name);

		void CheckCycle(string name)
		{
			if (!memo.TryGetValue(name, out var attr) || checkedNames.Contains(name))
				return;
			if (!active.Add(name))
			{
				PropertyError(attr, $"Цикл зависимостей #[memo] у свойства '{name}'");
				return;
			}
			foreach (var dependency in attr.Arguments)
				CheckCycle(dependency);
			active.Remove(name);
			checkedNames.Add(name);
		}
	}

	private void PropertyError(AttributeNode attr, string message) =>
		_diagnostics.Add(new Diagnostic("KRN2101", message, attr.Span));

	private static FieldSymbol HiddenField(TypeSymbol owner, List<FieldSymbol> fields, string name,
		KernType type, ExpressionNode? initializer = null)
	{
		var field = new FieldSymbol($"#{owner.Name}:{name}", type, false, false, Accessibility.Private, initializer, false)
		{
			Owner = owner,
			IsBackingField = true
		};
		fields.Add(field);
		return field;
	}

	private PropertyMemberNode? ExpandObservable(PropertyMemberNode node, PropertySymbol property,
		TypeSymbol owner, TypeParameterScope scope, List<FieldSymbol> fields, AttributeNode attr)
	{
		if (!node.IsAuto || property.Getter is null || property.Setter is null || property.Init is not null)
		{
			PropertyError(attr, "#[observable] требует автосвойство с get и set");
			return null;
		}

		var span = attr.Span;
		IdentifierExpression Id(string name) => new(name, span);
		var ready = owner.ObservableReady ??= HiddenField(owner, fields, "ready", PrimitiveType.Bool, Id("false"));
		var storage = HiddenField(owner, fields, node.Name, property.Type, node.Initializer);
		var pair = new TupleTypeSyntax(
			[new(node.Type, "old_value", span), new(node.Type, "new_value", span)], span);
		var eventType = new NamedTypeSyntax("event", [pair], [null], false, false, span);
		var create = new GenericCallExpression(Id("event"), [pair], [], span);
		string changed = node.Name + "_changed";
		fields.Add(CollectField(new FieldMemberNode(eventType, changed, false, create, span,
			Accessibility: node.Accessibility), owner, scope));

		var value = Id(property.Setter.Parameters[0].Name);
		var previous = Id("#previous");
		var oldValue = new LocalDeclarationStatement(null, previous.Name, Id(storage.Name), false, span);
		var write = new AssignmentStatement(Id(storage.Name), "=", value, span);
		var test = new BinaryExpression(Id(ready.Name), "&&", new BinaryExpression(previous, "!=", value, span), span);
		var emit = new CallExpression(new MemberAccessExpression(Id(changed), "emit", false, span),
			[new TupleExpression([previous, value], span, ["old_value", "new_value"])], span);
		var notify = new ExpressionStatement(new IfExpression(test,
			new BlockStatement([new ExpressionStatement(emit, span)], span), null, span), span);
		return node with
		{
			Initializer = null,
			Accessors = [
				new(AccessorKind.Get, Id(storage.Name), span),
				node.Accessors.First(a => a.Kind == AccessorKind.Set) with
				{
					Body = new BlockStatement([oldValue, write, notify], span)
				}
			]
		};
	}

	private PropertyMemberNode? ExpandMemo(PropertyMemberNode node, PropertySymbol property, TypeSymbol owner,
		List<FieldSymbol> fields, List<PropertySymbol> properties, List<FunctionSymbol> methods, AttributeNode attr)
	{
		if (property.Getter?.Body is not { } original || property.Setter is not null || property.Init is not null)
		{
			PropertyError(attr, "#[memo] требует вычисляемое свойство только с get");
			return null;
		}

		var span = attr.Span;
		IdentifierExpression Id(string name) => new(name, span);
		FieldSymbol Cache(string suffix, KernType type, ExpressionNode? initial = null) =>
			HiddenField(owner, fields, node.Name + ":" + suffix, type, initial);
		var cached = Cache("value", property.Type);
		var ready = Cache("ready", PrimitiveType.Bool, Id("false"));
		ExpressionNode valid = Id(ready.Name);
		var read = new List<StatementNode>();
		var save = new List<StatementNode>();
		var seen = new HashSet<string>(StringComparer.Ordinal) { node.Name };
		foreach (string name in attr.Arguments)
		{
			var field = fields.Find(f => f.Name == name && !f.IsBackingField && !f.IsStatic);
			var dependency = properties.Find(p => p.Name == name && !p.IsStatic && p.CanRead);
			if (!seen.Add(name) || (field?.Type ?? dependency?.Type) is not { } type)
			{
				PropertyError(attr, $"Недопустимая или повторная зависимость '{name}' свойства '{node.Name}' в #[memo]");
				return null;
			}
			var snapshot = Cache("dep:" + name, type);
			var current = Id("#current:" + name);
			read.Add(new LocalDeclarationStatement(null, current.Name,
				new MemberAccessExpression(new SelfExpression(span), name, false, span), false, span));
			var equal = new BinaryExpression(Id(snapshot.Name), "==", current, span);
			valid = new BinaryExpression(valid, "&&", equal, span);
			save.Add(new AssignmentStatement(Id(snapshot.Name), "=", current, span));
		}

		// Сохраняем отдельное тело для ранних ret. При панике кеш не меняется.
		string compute = "#compute:" + node.Name;
		methods.Add(new FunctionSymbol(compute, FunctionKind.Method)
		{
			Owner = owner,
			ReturnType = property.Type,
			Accessibility = Accessibility.Private,
			Body = original,
			Declaration = node
		});
		var hit = new BlockStatement([new ReturnStatement(Id(cached.Name), span)], span);
		read.Add(new ExpressionStatement(new IfExpression(valid, hit, null, span), span));
		read.Add(new AssignmentStatement(Id(cached.Name), "=", new CallExpression(Id(compute), [], span), span));
		read.AddRange(save);
		read.Add(new AssignmentStatement(Id(ready.Name), "=", Id("true"), span));
		read.Add(new ReturnStatement(Id(cached.Name), span));
		return node with
		{
			ExpressionBody = null,
			Accessors = [new(AccessorKind.Get, new BlockStatement(read, span), span)]
		};
	}
}
