using Kern.Binding.Attributes;
using Kern.Vm.Values;
using Markdig;
using Markdig.Syntax;
using MarkdownEngine = Markdig.Markdown;

namespace Kern.Runtime.Markdown;

[KernType("markdown_document")]
public sealed record Document(MarkdownDocument Tree, string Source);

[KernModule("kern.markdown")]
public static class MarkdownApi
{
	internal static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
		.UsePipeTables().UseEmphasisExtras().UseTaskLists().DisableHtml().Build();

	[KernMember]
	public static Document Parse(string text) => new(MarkdownEngine.Parse(text, Pipeline), text);

	[KernMember]
	public static string ToHtml(string text) => MarkdownEngine.ToHtml(text, Pipeline);

	[KernMember]
	public static string ToText(string text) => MarkdownEngine.ToPlainText(text, Pipeline);
}

[KernType("markdown_document")]
public static class DocumentMembers
{
	[KernMember]
	public static string ToHtml(KNativeBox self) => ((Document)self.Value).Tree.ToHtml(MarkdownApi.Pipeline);

	[KernMember]
	public static string ToText(KNativeBox self) => MarkdownApi.ToText(((Document)self.Value).Source);

	[KernProperty]
	public static int BlockCount(KNativeBox self) => ((Document)self.Value).Tree.Count;
}
