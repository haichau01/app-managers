using System.Text.RegularExpressions;
using AppManagers.UnitTests.Architecture;

namespace AppManagers.UnitTests.Persistence;

/// <summary>Tên bảng và cột đọc từ docs/design/glossary.md, nơi chốt một tên tiếng Anh cho mỗi khái niệm.</summary>
internal static partial class GlossaryNames
{
    private const string TablesSectionTitle = "## Bảng và phân hệ sở hữu";
    private const string RentalTablesTitle = "### Phòng trọ (schema `rental`)";
    private const string ColumnsSectionTitle = "## Cột của từng bảng";

    private static readonly string Glossary = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "docs", "design", "glossary.md"));

    private static readonly string[] TableSections = ReadSection(TablesSectionTitle).Split(RentalTablesTitle);

    /// <summary>Bảng phần chung và rửa xe: cột thứ hai của bảng "Bảng và phân hệ sở hữu".</summary>
    public static IReadOnlySet<string> Tables { get; } = ReadTableNames(TableSections[0]);

    /// <summary>Bảng phòng trọ, nằm trong schema riêng.</summary>
    public static IReadOnlySet<string> RentalTables { get; } = ReadTableNames(TableSections[1]);

    /// <summary>Mọi tên snake_case trong phần "Cột của từng bảng".</summary>
    public static IReadOnlySet<string> Columns { get; } = SnakeCaseIdentifier()
        .Matches(ReadSection(ColumnsSectionTitle))
        .Select(match => match.Groups["name"].Value)
        .ToHashSet();

    private static HashSet<string> ReadTableNames(string section) =>
        section
            .Split('\n')
            .Select(line => line.Split('|', StringSplitOptions.TrimEntries))
            .Where(cells => cells.Length > 2)
            .Select(cells => SnakeCaseIdentifier().Match(cells[2]))
            .Where(match => match.Success)
            .Select(match => match.Groups["name"].Value)
            .ToHashSet();

    private static string ReadSection(string title)
    {
        var start = Glossary.IndexOf(title, StringComparison.Ordinal);
        if (start < 0)
        {
            throw new InvalidOperationException($"Từ vựng không có phần \"{title}\".");
        }

        var next = Glossary.IndexOf("\n## ", start + title.Length, StringComparison.Ordinal);
        return next < 0 ? Glossary[start..] : Glossary[start..next];
    }

    [GeneratedRegex("`(?<name>[a-z][a-z0-9_]*)`")]
    private static partial Regex SnakeCaseIdentifier();
}
