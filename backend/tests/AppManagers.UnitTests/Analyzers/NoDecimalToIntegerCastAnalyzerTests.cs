using System.Collections.Immutable;
using AppManagers.Analyzers;
using Microsoft.CodeAnalysis;

namespace AppManagers.UnitTests.Analyzers;

/// <summary>
/// Analyzer AM0002 cấm ép decimal sang số nguyên, vì phép ép cắt phần lẻ thay vì làm tròn
/// AwayFromZero (mục 16.2 tài liệu thiết kế). Mỗi đoạn mẫu là một thành viên của lớp Sample.
/// </summary>
public sealed class NoDecimalToIntegerCastAnalyzerTests
{
    public static TheoryData<string> DecimalToIntegerCasts =>
    [
        "public long Discount(long price, decimal percent) => (long)(price * percent / 100m);",
        "public int Method(decimal quantity) => (int)quantity;",
        "public long? Method(decimal? amount) => (long?)amount;",
        "public long Method(decimal amount) { checked { return (long)amount; } }",
    ];

    public static TheoryData<string> AllowedConversions =>
    [
        "public decimal Method(long price) => price;",
        "public decimal Method(long price) => (decimal)price;",
        "public long Method(int quantity) => quantity;",
        "public int Method(long value) => (int)value;",
    ];

    [Theory]
    [MemberData(nameof(DecimalToIntegerCasts))]
    public async Task ReportsDecimalToIntegerCast(string member)
    {
        var diagnostics = await AnalyzeAsync(member);

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == NoDecimalToIntegerCastAnalyzer.DiagnosticId);
    }

    [Theory]
    [MemberData(nameof(AllowedConversions))]
    public async Task AllowsConversionsThatDoNotDropFractions(string member)
    {
        var diagnostics = await AnalyzeAsync(member);

        Assert.Empty(diagnostics);
    }

    private static Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string member) =>
        AnalyzerTestRunner.AnalyzeMemberAsync(new NoDecimalToIntegerCastAnalyzer(), member);
}
