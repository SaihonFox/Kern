using Kern.Binding.Attributes;

namespace Kern.Tests.Features.Support;

/// <summary>Проверка диагностики CLR-делегатов в генераторе привязок.</summary>
[KernModule("test_delegates")]
public static class TestDelegateNatives
{
	[KernMember]
	public static int InvokeTwice([KernParameterType("fun(i32)->i32")] Func<int, int> function, int value) =>
		function(function(value));
}
