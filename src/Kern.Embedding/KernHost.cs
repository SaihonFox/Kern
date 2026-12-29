using System.Reflection;
using System.Text.RegularExpressions;
using Kern.Binding.Attributes;
using Kern.Binding.Catalog;
using Kern.Binding.Mapping;
using Kern.Binding.Marshalling;
using Kern.Binding.Resolution;
using Kern.Vm.Native;
using Kern.Vm.Values;

namespace Kern.Embedding;

/// <summary>Набор явно разрешённых привязок для отдельных экземпляров скрипта.</summary>
public sealed class KernHost
{
	private readonly HashSet<Type> _exports = [];
	private readonly Dictionary<string, Delegate> _callbacks = [];
	private readonly Dictionary<string, (Type Type, object Initial)> _variables = [];

	public KernHost Register(Type type)
	{
		ArgumentNullException.ThrowIfNull(type);
		if (!type.IsDefined(typeof(KernTypeAttribute), false) && !type.IsDefined(typeof(KernModuleAttribute), false))
			throw new ArgumentException("Ожидался тип с атрибутом KernType или KernModule.", nameof(type));
		_exports.Add(type);
		return this;
	}

	public KernHost Bind(string name, Delegate callback)
	{
		ArgumentNullException.ThrowIfNull(callback);
		CheckName(name);
		_callbacks.Add(name, callback);
		return this;
	}

	public KernHost Variable<T>(string name, T initial) where T : notnull
	{
		CheckName(name);
		ArgumentNullException.ThrowIfNull(initial);
		if (!typeof(T).IsPrimitive && typeof(T) != typeof(string) && typeof(T) != typeof(Half))
			throw new ArgumentException("Переменная должна быть скаляром или строкой.", nameof(initial));
		_variables.Add(name, (typeof(T), initial));
		return this;
	}

	private static void CheckName(string name)
	{
		if (!Regex.IsMatch(name, @"\A[a-z_][a-z0-9_]*\z"))
			throw new ArgumentException("Ожидалось имя в snake_case.", nameof(name));
	}

	public KernScript Compile(string source, KernLimits? limits = null)
	{
		ArgumentNullException.ThrowIfNull(source);
		var variables = _variables.ToDictionary();
		var functions = new List<NativeFunctionDescriptor>();
		var bindings = new Dictionary<string, NativeBinding>();
		foreach (var (name, callback) in _callbacks)
		{
			MethodInfo signature = callback.GetType().GetMethod("Invoke")!;
			var parameters = signature.GetParameters();
			Add(name, signature.ReturnType, [.. parameters.Select(p => p.ParameterType)], args =>
			{
				object?[] values = new object?[args.Length];
				for (int i = 0; i < args.Length; i++)
					values[i] = KMarshal.To(args[i], parameters[i].ParameterType);
				return KMarshal.FromReturn(callback.DynamicInvoke(values), signature.ReturnType);
			});
		}
		foreach (var (name, (type, _)) in variables)
		{
			Add("get_" + name, type, [], _ => KMarshal.FromObject(variables[name].Initial));
			Add("set_" + name, typeof(void), [type], args =>
			{
				variables[name] = (type, KMarshal.To(args[0], type)!);
				return KValue.Void;
			});
		}

		var catalog = NativeCatalog.FromExports(_exports, new NativeModuleDescriptor
		{
			Name = "host", ClrType = typeof(KernHost), Functions = functions,
		});
		if (catalog.Diagnostics.Count > 0)
			throw new ArgumentException(string.Join(Environment.NewLine, catalog.Diagnostics));
		return new KernScript(source, catalog, new Resolver(catalog, bindings), variables, limits);

		void Add(string name, Type result, Type[] parameters, Func<KValue[], KValue> invoke)
		{
			string[] types = [.. parameters.Select(t => TypeMapping.ToKern(t))];
			string key = NativeKey.Create("host", name, NativeMemberKind.Method, true, types);
			functions.Add(new NativeFunctionDescriptor
			{
				Name = name, Owner = "host", OwnerIsModule = true,
				NativeKey = key, KeyTypes = types, ReturnType = TypeMapping.ToKern(result),
				Parameters = [.. types.Select((t, i) => new NativeParameterDescriptor($"arg{i}", t))],
			});
			bindings.Add(key, new NativeBinding
			{
				ParameterCount = parameters.Length, Invoke = (_, args, _) => invoke(args),
			});
		}
	}

	private sealed class Resolver(NativeCatalog catalog, Dictionary<string, NativeBinding> bindings) : INativeResolver
	{
		private readonly NativeResolver _native = new(catalog);
		private readonly HashSet<string> _allowed = [.. catalog.Functions.Select(f => f.NativeKey)];

		public bool TryResolve(string key, out NativeBinding binding) =>
			bindings.TryGetValue(key, out binding!) || (_allowed.Contains(key) && _native.TryResolve(key, out binding!));
	}
}
