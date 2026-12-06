using Kern.Binding.Catalog;
using Kern.Compiler.Compilation;

namespace Kern.Lsp.Analysis;

/// <summary>Исходники и каталог выбранной цели сборки.</summary>
public sealed record AnalysisProject(IReadOnlyList<ProjectSourceFile> Files, NativeCatalog Catalog);
