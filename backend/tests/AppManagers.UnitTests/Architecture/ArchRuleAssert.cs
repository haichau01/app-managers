using ArchUnitNET.Fluent;

namespace AppManagers.UnitTests.Architecture;

internal static class ArchRuleAssert
{
    public static void NoViolations(ArchRule<ArchUnitNET.Domain.IType> rule, ArchUnitNET.Domain.Architecture architecture)
    {
        var violations = rule
            .Evaluate(architecture)
            .Where(result => !result.Passed)
            .Select(result => result.Description)
            .ToList();

        None(violations);
    }

    // In đủ từng vi phạm, mỗi dòng một lớp; Assert.Empty cắt ngắn nội dung
    public static void None(List<string> violations) =>
        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
}
