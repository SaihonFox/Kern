using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Cli.Debug;

/// <summary>
/// Лямбды отладочных выражений: <c>fun(i32 n) -&gt; i32 n * n</c>, <c>fun(str s) { … }</c>.
/// Тело вычисляется при вызове в области, где видны параметры и захваченные имена
/// окружающего выражения. Лямбда — вызываемое значение Kern (<see cref="KClrDelegate"/>),
/// поэтому её можно передать функции, методу или <c>list.map</c>/<c>filter</c>.
/// </summary>
internal static partial class DebugExpression
{
	private sealed partial class Evaluator
	{
		private KValue ParseLambda()
		{
			List<string> parameters = ParseLambdaParameters();
			if (TryTake("->"))
				SkipReturnType();
			CapturedBody body = CaptureBody("тело лямбды");
			Scope? closure = _scope;
			DebugPauseInfo frame = pause;
			var invoke = new Func<KValue[], KValue>(arguments =>
			{
				if (arguments.Length != parameters.Count)
					throw new FormatException(
						$"лямбда ждёт {parameters.Count} аргументов, передано {arguments.Length}");
				var values = new Dictionary<string, KValue>(parameters.Count, StringComparer.Ordinal);
				for (var index = 0; index < parameters.Count; index++)
					values[parameters[index]] = arguments[index];
				return EvaluateText(body.Text, frame, new Scope(values, closure), body.IsBlock);
			});
			return KValue.Obj(new KClrDelegate(invoke, (_, arguments) => invoke(arguments)));
		}

		private List<string> ParseLambdaParameters()
		{
			var parameters = new List<string>();
			if (!TryTake("("))
				return parameters;
			if (TryTake(")"))
				return parameters;
			while (true)
			{
				parameters.Add(ParseLambdaParameter());
				if (TryTake(")"))
					return parameters;
				Expect(",");
			}
		}

		/// <summary>Параметр лямбды: тип необязателен, имя — последний идентификатор.</summary>
		private string ParseLambdaParameter()
		{
			var identifiers = new List<string>();
			var depth = 0;
			while (true)
			{
				SkipSpaces();
				if (AtEnd)
					break;
				char symbol = text[_position];
				if (depth == 0 && symbol is ',' or ')')
					break;
				if (symbol == '<')
				{
					depth++;
					_position++;
					continue;
				}
				if (symbol == '>')
				{
					depth = System.Math.Max(0, depth - 1);
					_position++;
					continue;
				}
				if (char.IsLetter(symbol) || symbol is '_' or '$')
				{
					identifiers.Add(ParseIdentifier());
					continue;
				}
				_position++;
			}

			if (identifiers.Count == 0)
				throw new FormatException("ожидалось имя параметра лямбды");
			return identifiers[^1];
		}

		/// <summary>Пропустить явный тип результата после <c>-&gt;</c> (например, <c>list&lt;i32&gt;</c>).</summary>
		private void SkipReturnType()
		{
			SkipSpaces();
			int start = _position;
			var depth = 0;
			while (!AtEnd)
			{
				char symbol = text[_position];
				if (symbol == '<')
				{
					depth++;
					_position++;
					continue;
				}
				if (symbol == '>')
				{
					if (depth == 0)
						break;
					depth--;
					_position++;
					continue;
				}
				if (depth == 0 &&
					(char.IsWhiteSpace(symbol) || symbol is '(' or '{' or '=' or ';' or ',' or ')' or ']' or '}'))
					break;
				if (char.IsLetterOrDigit(symbol) || symbol is '_' or '.' or '?' or '$' || (depth > 0 && symbol == ' '))
				{
					_position++;
					continue;
				}
				break;
			}

			if (_position == start)
				throw new FormatException("ожидался тип результата лямбды после '->'");
		}

		private static KValue EvaluateText(
			string text,
			DebugPauseInfo pause,
			Scope? scope,
			bool block)
		{
			var evaluator = new Evaluator(text, pause, scope);
			KValue value = block ? evaluator.EvaluateBlock() : evaluator.ParseExpression();
			if (!evaluator.AtEnd)
				throw new FormatException($"лишний текст '{evaluator.Rest}'");
			return value;
		}

		/// <summary>Блок отладочного выражения: выражения через <c>;</c>/переводы строк, результат — последнее.</summary>
		private KValue EvaluateBlock()
		{
			KValue value = KValue.Nil;
			while (true)
			{
				while (!AtEnd && (char.IsWhiteSpace(text[_position]) || text[_position] == ';'))
					_position++;
				if (AtEnd)
					return value;
				value = ParseExpression();
			}
		}
	}
}
