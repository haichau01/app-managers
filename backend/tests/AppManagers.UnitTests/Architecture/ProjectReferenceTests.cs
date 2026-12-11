using System.Xml.Linq;

namespace AppManagers.UnitTests.Architecture;

/// <summary>
/// Chiều phụ thuộc giữa các project, theo sơ đồ mục 1 thiết kế source base.
/// Build đã báo lỗi khi dùng kiểu của project không được tham chiếu; test này chặn
/// việc thêm tham chiếu sai vào .csproj, và việc bật lại tham chiếu bắc cầu.
/// </summary>
public sealed class ProjectReferenceTests
{
    private const string HostProject = "AppManagers.Host";

    // Chỉ chạy lúc build, không có trong bản chạy của app
    private const string AnalyzersProject = "AppManagers.Analyzers";
    private static readonly Dictionary<string, string[]> AllowedReferences = new()
    {
        // Analyzer gắn vào mọi project qua Directory.Build.props, không qua .csproj
        ["AppManagers.Analyzers"] = [],
        ["AppManagers.Shared"] = [],
        ["AppManagers.Infrastructure"] = ["AppManagers.Shared"],
        // Host tham chiếu mọi project chạy được, để bản build có đủ DLL (xem HostReferencesEveryRuntimeProject).
        // ArchitectureRulesTests giới hạn kiểu mà Host được dùng.
        ["AppManagers.Host"] =
        [
            "AppManagers.Shared",
            "AppManagers.Infrastructure",
            "CarWash.Api",
            "CarWash.Infrastructure",
            "CarWash.Application",
            "CarWash.Domain",
            "Rental.Api",
            "Rental.Infrastructure",
            "Rental.Application",
            "Rental.Domain",
        ],
        ["CarWash.Domain"] = ["AppManagers.Shared"],
        ["CarWash.Application"] = ["AppManagers.Shared", "CarWash.Domain"],
        ["CarWash.Infrastructure"] =
        [
            "AppManagers.Shared",
            "AppManagers.Infrastructure",
            "CarWash.Domain",
            "CarWash.Application",
        ],
        ["CarWash.Api"] = ["AppManagers.Shared", "CarWash.Application"],

        // Phòng trọ tách rời rửa xe (D2): không module nào tham chiếu module kia
        ["Rental.Domain"] = ["AppManagers.Shared"],
        ["Rental.Application"] = ["AppManagers.Shared", "Rental.Domain"],
        ["Rental.Infrastructure"] =
        [
            "AppManagers.Shared",
            "AppManagers.Infrastructure",
            "Rental.Domain",
            "Rental.Application",
        ],
        ["Rental.Api"] = ["AppManagers.Shared", "Rental.Application"],
    };

    public static TheoryData<string> ProjectNames => [.. AllowedReferences.Keys];

    [Fact]
    public void EverySourceProjectHasAnAllowedReferenceList()
    {
        var projectNamesOnDisk = FindSourceProjectFiles().Keys.Order();

        Assert.Equal(AllowedReferences.Keys.Order(), projectNamesOnDisk);
    }

    [Theory]
    [MemberData(nameof(ProjectNames))]
    public void ProjectReferencesExactlyTheAllowedProjects(string projectName)
    {
        var projectFile = FindSourceProjectFiles()[projectName];

        var actualReferences = ReadProjectReferences(projectFile).Order();

        Assert.Equal(AllowedReferences[projectName].Order(), actualReferences);
    }

    /// <summary>
    /// Tham chiếu bắc cầu đã tắt nên bản build của Host chỉ có DLL của project Host khai trực tiếp.
    /// Thêm project (ví dụ module mới) mà quên khai ở Host thì app lỗi lúc chạy, không lỗi lúc build.
    /// </summary>
    [Fact]
    public void HostReferencesEveryRuntimeProject()
    {
        var sourceProjectFiles = FindSourceProjectFiles();
        var runtimeProjects = sourceProjectFiles.Keys
            .Where(projectName => projectName is not (AnalyzersProject or HostProject))
            .Order();

        var hostReferences = ReadProjectReferences(sourceProjectFiles[HostProject]).Order();

        Assert.Equal(runtimeProjects, hostReferences);
    }

    [Fact]
    public void TransitiveProjectReferencesAreDisabled()
    {
        var buildProps = XDocument.Load(Path.Combine(RepositoryPaths.Backend, "Directory.Build.props"));

        var setting = buildProps.Descendants("DisableTransitiveProjectReferences").Single().Value;

        Assert.Equal("true", setting);
    }

    [Theory]
    [MemberData(nameof(ProjectNames))]
    public void ProjectDoesNotOverrideTransitiveReferenceSetting(string projectName)
    {
        var projectFile = XDocument.Load(FindSourceProjectFiles()[projectName]);

        // Một .csproj tự bật lại tham chiếu bắc cầu thì project đó dùng được kiểu của project gián tiếp
        Assert.Empty(projectFile.Descendants("DisableTransitiveProjectReferences"));
    }

    private static Dictionary<string, string> FindSourceProjectFiles() =>
        Directory
            .EnumerateFiles(RepositoryPaths.BackendSource, "*.csproj", SearchOption.AllDirectories)
            .ToDictionary(path => Path.GetFileNameWithoutExtension(path), path => path);

    private static IEnumerable<string> ReadProjectReferences(string projectFile) =>
        XDocument
            .Load(projectFile)
            .Descendants("ProjectReference")
            .Select(reference => reference.Attribute("Include")!.Value)
            // Đường dẫn có thể dùng "\" khi thêm bằng lệnh dotnet trên Windows
            .Select(includePath => Path.GetFileNameWithoutExtension(includePath.Replace('\\', '/')));
}
