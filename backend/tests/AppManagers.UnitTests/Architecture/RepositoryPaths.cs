namespace AppManagers.UnitTests.Architecture;

/// <summary>Đường dẫn trong repo, tìm từ thư mục chạy test đi ngược lên tới file solution.</summary>
internal static class RepositoryPaths
{
    private const string SolutionFileName = "AppManagers.slnx";

    public static string Root { get; } = FindRoot();

    public static string Backend => Path.Combine(Root, "backend");

    public static string BackendSource => Path.Combine(Backend, "src");

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, SolutionFileName)))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException($"Không tìm thấy {SolutionFileName} từ {AppContext.BaseDirectory}.");
    }
}
