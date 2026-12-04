using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AppManagers.Analyzers;

/// <summary>
/// Báo lỗi khi ép decimal sang số nguyên, như (long)(price * percent / 100m): phép ép cắt bỏ phần lẻ,
/// không làm tròn AwayFromZero. Mọi lần làm tròn phải qua MoneyRounding (mục 16.2 tài liệu thiết kế).
/// BannedApiAnalyzers không bắt được phép ép dựng sẵn này.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NoDecimalToIntegerCastAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "AM0002";

    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Không ép decimal sang số nguyên",
        messageFormat: "Không ép decimal sang {0}: phần lẻ bị cắt bỏ. Làm tròn qua MoneyRounding (mục 16.2).",
        category: "Correctness",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(ReportDecimalToIntegerCast, OperationKind.Conversion);
    }

    private static void ReportDecimalToIntegerCast(OperationAnalysisContext context)
    {
        var conversion = (IConversionOperation)context.Operation;
        if (conversion.Operand.Type is not { } fromType || conversion.Type is not { } toType)
        {
            return;
        }

        var isDecimalToInteger = WithoutNullable(fromType).SpecialType == SpecialType.System_Decimal
            && IsInteger(WithoutNullable(toType));
        if (!isDecimalToInteger)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, conversion.Syntax.GetLocation(), toType.ToDisplayString()));
    }

    // (long?)amount với amount là decimal? cũng cắt phần lẻ
    private static ITypeSymbol WithoutNullable(ITypeSymbol type) =>
        type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
            ? nullable.TypeArguments[0]
            : type;

    private static bool IsInteger(ITypeSymbol type) =>
        type.SpecialType is SpecialType.System_SByte
            or SpecialType.System_Byte
            or SpecialType.System_Int16
            or SpecialType.System_UInt16
            or SpecialType.System_Int32
            or SpecialType.System_UInt32
            or SpecialType.System_Int64
            or SpecialType.System_UInt64;
}
