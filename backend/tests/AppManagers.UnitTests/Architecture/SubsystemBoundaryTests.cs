using System.Reflection;
using ArchUnitNET.Fluent;
using ArchLoader = ArchUnitNET.Loader.ArchLoader;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace AppManagers.UnitTests.Architecture;

/// <summary>
/// Chiều phụ thuộc giữa các phân hệ trong Domain và Application (mục 2 thiết kế source base).
/// Liệt kê đúng các cạnh cho phép; không ngầm cho phép bắc cầu (Sales dùng Receivables, Receivables dùng
/// Cashbook, nhưng Receivables không được dùng Sales).
/// </summary>
public sealed class SubsystemBoundaryTests
{
    // Phân hệ dùng chung, mọi phân hệ được dùng
    private const string Common = "Common";

    // Interface của Application (ICarWashRowLocks...), chỉ Application dùng
    private const string Abstractions = "Abstractions";

    // Phân hệ → các phân hệ khác nó được dùng. Thêm phân hệ thì thêm vào đây và vào từ vựng
    private static readonly Dictionary<string, string[]> AllowedDependencies = new()
    {
        ["Catalog"] = [],
        ["Cashbook"] = [],
        ["Receivables"] = ["Cashbook"],
        ["Inventory"] = ["Catalog", "Cashbook"],
        ["Sales"] = ["Receivables", "Inventory", "Cashbook", "Catalog"],
        // Báo cáo chỉ có truy vấn đọc, được đọc mọi phân hệ; không phân hệ nào dùng báo cáo
        ["Reports"] = ["Catalog", "Cashbook", "Receivables", "Inventory", "Sales"],
    };

    private static readonly Assembly SharedAssembly = Assembly.Load(new AssemblyName("AppManagers.Shared"));
    private static readonly Assembly CarWashDomainAssembly = Assembly.Load(new AssemblyName("CarWash.Domain"));
    private static readonly Assembly CarWashApplicationAssembly = Assembly.Load(new AssemblyName("CarWash.Application"));

    private static readonly ArchUnitNET.Domain.Architecture Architecture = new ArchLoader()
        .LoadAssemblies(SharedAssembly, CarWashDomainAssembly, CarWashApplicationAssembly)
        .Build();

    public static TheoryData<string> Subsystems => [.. AllowedDependencies.Keys];

    [Fact]
    public void EveryCarWashNamespaceBelongsToAKnownSubsystem()
    {
        var knownFolders = AllowedDependencies.Keys.Append(Common).Append(Abstractions).ToHashSet();

        var unknownNamespaces = new[] { CarWashDomainAssembly, CarWashApplicationAssembly }
            .SelectMany(assembly => assembly.GetTypes())
            .Select(type => type.Namespace)
            .OfType<string>()
            .Where(typeNamespace => !knownFolders.Contains(SubsystemOf(typeNamespace)))
            .Distinct()
            .Order()
            .ToList();

        Assert.Empty(unknownNamespaces);
    }

    [Theory]
    [MemberData(nameof(Subsystems))]
    public void SubsystemUsesOnlyAllowedSubsystems(string subsystem)
    {
        var forbiddenSubsystems = AllowedDependencies.Keys
            .Except(AllowedDependencies[subsystem])
            .Where(other => other != subsystem)
            .ToList();
        if (forbiddenSubsystems.Count == 0)
        {
            return;
        }

        var forbiddenTypes = Types().That().ResideInNamespaceMatching(CarWashNamespacePattern(forbiddenSubsystems));

        var rule = Types()
            .That().ResideInNamespaceMatching(CarWashNamespacePattern([subsystem]))
            .Should().NotDependOnAny(forbiddenTypes)
            // Application chưa có use case nào; Reports chưa có gì
            .WithoutRequiringPositiveResults();

        AssertNoViolations(rule);
    }

    [Fact]
    public void CarWashDomainDoesNotUseApplicationAbstractions()
    {
        var abstractions = Types().That().ResideInNamespaceMatching(CarWashNamespacePattern([Abstractions]));

        var rule = Types()
            .That().ResideInAssembly(CarWashDomainAssembly)
            .Should().NotDependOnAny(abstractions)
            .WithoutRequiringPositiveResults();

        AssertNoViolations(rule);
    }

    /// <summary>Phần chung theo cùng quy tắc: Domain của Auth, Settings không dùng Application hay Abstractions (mục 1).</summary>
    [Fact]
    public void SharedDomainDoesNotUseApplicationOrAbstractions()
    {
        var applicationTypes = Types().That().ResideInNamespaceMatching(
            @"^AppManagers\.Shared\.(Abstractions(\..*)?|[A-Za-z]+\.Application(\..*)?)$");

        var rule = Types()
            .That().ResideInNamespaceMatching(@"^AppManagers\.Shared\.[A-Za-z]+\.Domain(\..*)?$")
            .Should().NotDependOnAny(applicationTypes);

        AssertNoViolations(rule);
    }

    // CarWash.Domain.Sales, CarWash.Application.Sales.Checkout... thì phân hệ là Sales
    private static string SubsystemOf(string typeNamespace)
    {
        var parts = typeNamespace.Split('.');
        return parts.Length > 2 ? parts[2] : string.Empty;
    }

    private static string CarWashNamespacePattern(IEnumerable<string> subsystems) =>
        $@"^CarWash\.(Domain|Application)\.({string.Join('|', subsystems)})(\..*)?$";

    private static void AssertNoViolations(ArchRule<ArchUnitNET.Domain.IType> rule)
    {
        var violations = rule
            .Evaluate(Architecture)
            .Where(result => !result.Passed)
            .Select(result => result.Description)
            .ToList();

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }
}
