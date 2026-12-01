using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace MinionLib.Tests;

/// <summary>
///     在内存中编译一段“使用方模组”的源码，并运行 MinionLib 的全部源生成器。
/// </summary>
internal static class GeneratorTestHelper
{
    private static readonly Lazy<ImmutableArray<MetadataReference>> References = new(LoadReferences);

    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview);

    public static GeneratorResult Run(string source)
    {
        var compilation = CSharpCompilation.Create(
            "ConsumerMod",
            [CSharpSyntaxTree.ParseText(source, ParseOptions)],
            References.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var generators = typeof(MinionLib.Generators.ComponentStatePropertyGenerator).Assembly.GetTypes()
            .Where(t => typeof(IIncrementalGenerator).IsAssignableFrom(t) && !t.IsAbstract)
            .Select(t => ((IIncrementalGenerator)Activator.CreateInstance(t)!).AsSourceGenerator())
            .ToArray();

        var driver = CSharpGeneratorDriver.Create(generators, parseOptions: ParseOptions)
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out var generatorDiagnostics);

        var runResult = driver.GetRunResult();
        return new GeneratorResult(
            generatorDiagnostics,
            output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToImmutableArray(),
            runResult.GeneratedTrees.ToDictionary(t => Path.GetFileName(t.FilePath), t => t.ToString()));
    }

    private static ImmutableArray<MetadataReference> LoadReferences()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "compile-references.txt");
        return File.ReadAllLines(path)
            .Where(l => l.Length > 0 && File.Exists(l))
            .Distinct()
            .Select(l => (MetadataReference)MetadataReference.CreateFromFile(l))
            .ToImmutableArray();
    }
}

internal sealed record GeneratorResult(
    ImmutableArray<Diagnostic> GeneratorDiagnostics,
    ImmutableArray<Diagnostic> CompilationErrors,
    IReadOnlyDictionary<string, string> GeneratedSources)
{
    public IEnumerable<string> GeneratorDiagnosticIds => GeneratorDiagnostics.Select(d => d.Id);

    public string Describe() => string.Join(Environment.NewLine,
        GeneratorDiagnostics.Concat(CompilationErrors).Select(d => d.ToString()));
}
