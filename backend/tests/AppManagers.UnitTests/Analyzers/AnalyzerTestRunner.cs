using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AppManagers.UnitTests.Analyzers;

/// <summary>Biên dịch một đoạn mẫu trong bộ nhớ rồi chạy analyzer cần thử.</summary>
internal static class AnalyzerTestRunner
{
    // Thư viện .NET đang chạy test, dùng làm thư viện cho đoạn mẫu
    private static readonly Lazy<MetadataReference[]> RuntimeReferences = new(() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToArray());

    /// <summary>Đoạn mẫu là một thành viên của lớp Sample.</summary>
    public static async Task<ImmutableArray<Diagnostic>> AnalyzeMemberAsync(
        DiagnosticAnalyzer analyzer,
        string member,
        string fileHeader = "")
    {
        var source = $$"""
            {{fileHeader}}
            using System;
            using System.Collections.Generic;

            public sealed class Sample
            {
                {{member}}
            }
            """;
        var compilation = CSharpCompilation.Create(
            assemblyName: "Sample",
            syntaxTrees: [CSharpSyntaxTree.ParseText(source, cancellationToken: TestContext.Current.CancellationToken)],
            references: RuntimeReferences.Value,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        // Đoạn mẫu phải biên dịch được, để lỗi của analyzer không bị lẫn với lỗi cú pháp
        var compileErrors = compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        Assert.Empty(compileErrors);

        return await compilation
            .WithAnalyzers([analyzer])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);
    }
}
