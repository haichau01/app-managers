using System.Reflection;
using ArchUnitNET.Fluent;
using ArchLoader = ArchUnitNET.Loader.ArchLoader;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace AppManagers.UnitTests.Architecture;

/// <summary>
/// Giới hạn phụ thuộc mà build không chặn được vì project vẫn phải tham chiếu nhau
/// (mục 1 thiết kế source base). Đọc mã đã build, kể cả thân hàm.
/// </summary>
public sealed class ArchitectureRulesTests
{
    // Program.cs dùng câu lệnh cấp cao nhất nên trình biên dịch tạo lớp Program, kèm lớp lồng bên trong
    private const string ProgramClassPattern = @"^Program([+/].*)?$";
    private const string MigrateCommandClassPattern = @"^AppManagers\.Host\.Commands\.MigrateCommand([+/].*)?$";
    private const string SharedCommonNamespacePattern = @"^AppManagers\.Shared\.Common(\..*)?$";

    private static readonly Assembly HostAssembly = LoadAssembly("AppManagers.Host");
    private static readonly Assembly SharedAssembly = LoadAssembly("AppManagers.Shared");
    private static readonly Assembly SharedInfrastructureAssembly = LoadAssembly("AppManagers.Infrastructure");
    private static readonly Assembly CarWashDomainAssembly = LoadAssembly("CarWash.Domain");
    private static readonly Assembly CarWashApplicationAssembly = LoadAssembly("CarWash.Application");
    private static readonly Assembly CarWashInfrastructureAssembly = LoadAssembly("CarWash.Infrastructure");

    private static readonly ArchUnitNET.Domain.Architecture Architecture = new ArchLoader()
        .LoadAssemblies(
            HostAssembly,
            SharedAssembly,
            SharedInfrastructureAssembly,
            CarWashDomainAssembly,
            CarWashApplicationAssembly,
            CarWashInfrastructureAssembly)
        .Build();

    [Fact]
    public void HostUsesInfrastructureOnlyInProgramAndMigrateCommand()
    {
        var infrastructureTypes = Types().That().ResideInAssembly(SharedInfrastructureAssembly, CarWashInfrastructureAssembly);

        var rule = Types()
            .That().ResideInAssembly(HostAssembly)
            .And().DoNotHaveFullNameMatching(ProgramClassPattern)
            .And().DoNotHaveFullNameMatching(MigrateCommandClassPattern)
            .Should().NotDependOnAny(infrastructureTypes);

        AssertNoViolations(rule);
    }

    /// <summary>
    /// Host tham chiếu CarWash.Application và CarWash.Domain chỉ để bản build có đủ DLL.
    /// Host đi vào module qua CarWash.Api, không gọi thẳng use case hay entity.
    /// </summary>
    [Fact]
    public void HostDoesNotUseCarWashApplicationOrDomain()
    {
        var moduleInnerTypes = Types().That().ResideInAssembly(CarWashApplicationAssembly, CarWashDomainAssembly);

        var rule = Types()
            .That().ResideInAssembly(HostAssembly)
            .Should().NotDependOnAny(moduleInnerTypes);

        AssertNoViolations(rule);
    }

    [Fact]
    public void CarWashDomainUsesOnlySharedCommon()
    {
        var sharedTypesOutsideCommon = Types()
            .That().ResideInAssembly(SharedAssembly)
            .And().DoNotResideInNamespaceMatching(SharedCommonNamespacePattern);

        var rule = Types()
            .That().ResideInAssembly(CarWashDomainAssembly)
            .Should().NotDependOnAny(sharedTypesOutsideCommon)
            // Domain chưa có kiểu nào; khi đó luật đúng hiển nhiên chứ không lỗi
            .WithoutRequiringPositiveResults();

        AssertNoViolations(rule);
    }

    /// <summary>
    /// CarWash.Api không tham chiếu Domain nên kiểu vào và ra của Application chỉ dùng chuỗi, số
    /// (trạng thái là chuỗi hằng như "DRAFT"). Build không chặn được: Api vẫn trả được kiểu
    /// chứa enum của Domain và JSON ra số 0 (đã thử ở bước 1).
    /// </summary>
    [Fact]
    public void CarWashApplicationPublicPropertiesDoNotUseDomainTypes()
    {
        var violations = CarWashApplicationAssembly
            .GetExportedTypes()
            .SelectMany(type => type
                .GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(property => UsesDomainType(property.PropertyType))
                .Select(property => $"{type.FullName}.{property.Name} có kiểu {property.PropertyType}"))
            .ToList();

        AssertNone(violations);
    }

    private static bool UsesDomainType(Type type)
    {
        if (type.Assembly == CarWashDomainAssembly)
        {
            return true;
        }

        // Mảng, List<...>, Nullable<...>
        var innerTypes = type.HasElementType ? [type.GetElementType()!] : type.GetGenericArguments();
        return innerTypes.Any(UsesDomainType);
    }

    private static void AssertNoViolations(ArchRule<ArchUnitNET.Domain.IType> rule)
    {
        var violations = rule
            .Evaluate(Architecture)
            .Where(result => !result.Passed)
            .Select(result => result.Description)
            .ToList();

        AssertNone(violations);
    }

    // In đủ từng vi phạm, mỗi dòng một lớp; Assert.Empty cắt ngắn nội dung
    private static void AssertNone(List<string> violations) =>
        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));

    // Nạp theo tên vì project chưa có kiểu nào để viết typeof(...)
    private static Assembly LoadAssembly(string assemblyName) => Assembly.Load(new AssemblyName(assemblyName));
}
