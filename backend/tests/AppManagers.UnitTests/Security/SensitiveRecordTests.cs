using System.Reflection;
using System.Runtime.CompilerServices;

namespace AppManagers.UnitTests.Security;

/// <summary>
/// Record tự in mọi thuộc tính khi ToString. Lỡ ghi một record vào log thì mật khẩu, mã phiên không được lộ (mục 11.3, 16.2).
/// Record nào có thuộc tính chuỗi tên chứa Password, Token hoặc IdNumber (số CCCD, mục 17.8) phải tự viết PrintMembers để che.
/// </summary>
public sealed class SensitiveRecordTests
{
    private const string Secret = "secret-value-1234";

    private static readonly string[] SensitiveNameParts = ["Password", "Token", "IdNumber"];

    private static readonly string[] AssemblyNames =
    [
        "AppManagers.Host",
        "AppManagers.Shared",
        "AppManagers.Infrastructure",
        "CarWash.Domain",
        "CarWash.Application",
        "CarWash.Infrastructure",
        "CarWash.Api",
        "Rental.Domain",
        "Rental.Application",
        "Rental.Infrastructure",
        "Rental.Api",
    ];

    public static TheoryData<string> SensitiveRecordNames()
    {
        var names = new TheoryData<string>();
        foreach (var type in SensitiveRecords())
        {
            names.Add(type.AssemblyQualifiedName!);
        }

        return names;
    }

    [Fact]
    public void FindsTheKnownSensitiveRecords()
    {
        // Không tìm ra record nào thì test bên dưới không kiểm tra gì: báo lỗi để biết cách tìm đã hỏng
        var names = SensitiveRecords().Select(type => type.Name).ToList();

        Assert.Contains("LoginRequest", names);
        Assert.Contains("LoginResult", names);
        Assert.Contains("TenantDetail", names);
    }

    [Theory]
    [MemberData(nameof(SensitiveRecordNames))]
    public void ToStringHidesSensitiveValues(string assemblyQualifiedName)
    {
        var type = Type.GetType(assemblyQualifiedName, throwOnError: true)!;
        var record = RuntimeHelpers.GetUninitializedObject(type);
        foreach (var property in SensitiveProperties(type))
        {
            property.SetValue(record, Secret);
        }

        Assert.DoesNotContain(Secret, record.ToString(), StringComparison.Ordinal);
    }

    private static IEnumerable<Type> SensitiveRecords() =>
        AssemblyNames
            .Select(name => Assembly.Load(new AssemblyName(name)))
            .SelectMany(assembly => assembly.GetTypes())
            .Where(IsRecord)
            .Where(type => SensitiveProperties(type).Any());

    // Trình biên dịch sinh hàm <Clone>$ cho mọi record class
    private static bool IsRecord(Type type) =>
        type.GetMethod("<Clone>$", BindingFlags.Public | BindingFlags.Instance) is not null;

    private static IEnumerable<PropertyInfo> SensitiveProperties(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.PropertyType == typeof(string) && property.CanWrite)
            .Where(property => SensitiveNameParts.Any(part => property.Name.Contains(part, StringComparison.Ordinal)));
}
