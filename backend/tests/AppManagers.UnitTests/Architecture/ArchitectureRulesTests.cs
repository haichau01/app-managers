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

    private static readonly Assembly RentalDomainAssembly = LoadAssembly("Rental.Domain");
    private static readonly Assembly RentalApplicationAssembly = LoadAssembly("Rental.Application");
    private static readonly Assembly RentalInfrastructureAssembly = LoadAssembly("Rental.Infrastructure");

    private static readonly ArchUnitNET.Domain.Architecture Architecture = new ArchLoader()
        .LoadAssemblies(
            HostAssembly,
            SharedAssembly,
            SharedInfrastructureAssembly,
            CarWashDomainAssembly,
            CarWashApplicationAssembly,
            CarWashInfrastructureAssembly,
            RentalDomainAssembly,
            RentalApplicationAssembly,
            RentalInfrastructureAssembly)
        .Build();

    [Fact]
    public void HostUsesInfrastructureOnlyInProgramAndMigrateCommand()
    {
        var infrastructureTypes = Types().That().ResideInAssembly(
            SharedInfrastructureAssembly, CarWashInfrastructureAssembly, RentalInfrastructureAssembly);

        var rule = Types()
            .That().ResideInAssembly(HostAssembly)
            .And().DoNotHaveFullNameMatching(ProgramClassPattern)
            .And().DoNotHaveFullNameMatching(MigrateCommandClassPattern)
            .Should().NotDependOnAny(infrastructureTypes);

        ArchRuleAssert.NoViolations(rule, Architecture);
    }

    /// <summary>
    /// Host tham chiếu Application và Domain của module chỉ để bản build có đủ DLL.
    /// Host đi vào module qua project Api của module, không gọi thẳng use case hay entity.
    /// </summary>
    [Fact]
    public void HostDoesNotUseModuleApplicationOrDomain()
    {
        var moduleInnerTypes = Types().That().ResideInAssembly(
            CarWashApplicationAssembly, CarWashDomainAssembly, RentalApplicationAssembly, RentalDomainAssembly);

        var rule = Types()
            .That().ResideInAssembly(HostAssembly)
            .Should().NotDependOnAny(moduleInnerTypes);

        ArchRuleAssert.NoViolations(rule, Architecture);
    }

    [Fact]
    public void ModuleDomainsUseOnlySharedCommon()
    {
        var sharedTypesOutsideCommon = Types()
            .That().ResideInAssembly(SharedAssembly)
            .And().DoNotResideInNamespaceMatching(SharedCommonNamespacePattern);

        var rule = Types()
            .That().ResideInAssembly(CarWashDomainAssembly, RentalDomainAssembly)
            .Should().NotDependOnAny(sharedTypesOutsideCommon);

        ArchRuleAssert.NoViolations(rule, Architecture);
    }

    /// <summary>
    /// Project Api của module không tham chiếu Domain nên kiểu vào và ra của Application chỉ dùng chuỗi, số
    /// (trạng thái là chuỗi hằng như "DRAFT"). Build không chặn được: Api vẫn trả được kiểu
    /// chứa enum của Domain và JSON ra số 0 (đã thử ở bước 1).
    /// </summary>
    [Fact]
    public void ModuleApplicationPublicPropertiesDoNotUseDomainTypes()
    {
        var violations = CarWashApplicationAssembly.GetExportedTypes()
            .Concat(RentalApplicationAssembly.GetExportedTypes())
            .SelectMany(type => type
                .GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(property => UsesDomainType(property.PropertyType))
                .Select(property => $"{type.FullName}.{property.Name} có kiểu {property.PropertyType}"))
            .ToList();

        ArchRuleAssert.None(violations);
    }

    private static bool UsesDomainType(Type type)
    {
        if (type.Assembly == CarWashDomainAssembly || type.Assembly == RentalDomainAssembly)
        {
            return true;
        }

        // Mảng, List<...>, Nullable<...>
        var innerTypes = type.HasElementType ? [type.GetElementType()!] : type.GetGenericArguments();
        return innerTypes.Any(UsesDomainType);
    }

    // Nạp theo tên vì CarWash.Application chưa có kiểu nào để viết typeof(...); các project khác nạp cùng cách cho đồng bộ
    private static Assembly LoadAssembly(string assemblyName) => Assembly.Load(new AssemblyName(assemblyName));
}
