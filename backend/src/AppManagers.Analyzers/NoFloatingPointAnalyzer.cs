using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AppManagers.Analyzers;

/// <summary>
/// Báo lỗi mọi chỗ dùng double hoặc float: tiền dùng long, số lượng và phần trăm dùng decimal
/// (mục 16.2 tài liệu thiết kế). BannedApiAnalyzers chỉ bắt được lời gọi hàm của kiểu,
/// không bắt được khai báo hay số như 1.5, nên cần analyzer này (mục 4.1 thiết kế source base).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NoFloatingPointAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "AM0001";

    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Không dùng double, float",
        messageFormat: "Không dùng {0}. Tiền dùng long, số lượng và phần trăm dùng decimal (mục 16.2).",
        category: "Correctness",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    // Mọi loại phép tính, trừ None (không phải phép tính thật)
    private static readonly ImmutableArray<OperationKind> AllOperationKinds = Enum
        .GetValues(typeof(OperationKind))
        .Cast<OperationKind>()
        .Where(kind => kind != OperationKind.None)
        .Distinct()
        .ToImmutableArray();

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSyntaxNodeAction(
            ReportWrittenFloatingPointType,
            SyntaxKind.PredefinedType,
            SyntaxKind.IdentifierName);
        context.RegisterOperationAction(ReportFloatingPointValue, AllOperationKinds);
    }

    /// <summary>
    /// Tên kiểu viết trong code: khai báo trường, thuộc tính, tham số, biến, var, ép kiểu,
    /// kiểu trong List&lt;double&gt;.
    /// </summary>
    private static void ReportWrittenFloatingPointType(SyntaxNodeAnalysisContext context)
    {
        var typeName = (ExpressionSyntax)context.Node;
        var symbol = context.SemanticModel.GetSymbolInfo(typeName, context.CancellationToken).Symbol;
        if (symbol is not ITypeSymbol type || !IsFloatingPoint(type))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, typeName.GetLocation(), type.ToDisplayString()));
    }

    /// <summary>
    /// Giá trị có kiểu double, float dù không viết tên kiểu, ví dụ (long)(price * 1.5)
    /// hay TimeSpan.TotalMinutes. Chỉ báo ở phép tính ngoài cùng để một biểu thức không báo nhiều lần.
    /// </summary>
    private static void ReportFloatingPointValue(OperationAnalysisContext context)
    {
        var operation = context.Operation;
        if (operation.Type is null || !IsFloatingPoint(operation.Type))
        {
            return;
        }

        var isInsideFloatingPointValue = operation.Parent?.Type is { } parentType && IsFloatingPoint(parentType);
        if (isInsideFloatingPointValue)
        {
            return;
        }

        context.ReportDiagnostic(
            Diagnostic.Create(Rule, operation.Syntax.GetLocation(), operation.Type.ToDisplayString()));
    }

    private static bool IsFloatingPoint(ITypeSymbol type)
    {
        var underlyingType = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
            ? nullable.TypeArguments[0]
            : type;

        return underlyingType.SpecialType is SpecialType.System_Double or SpecialType.System_Single;
    }
}
