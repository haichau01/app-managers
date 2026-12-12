using System.Globalization;
using AppManagers.Shared.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.Infrastructure.Persistence;

internal sealed class CodeGenerator(AppDbContext dbContext, TimeProvider timeProvider) : ICodeGenerator
{
    // HD000001: tiền tố và ít nhất 6 chữ số (mục 4.1); quá 999.999 thì tự dài thêm
    private const string NumberFormat = "D6";

    // KA-PT00001: mã có mã khu đứng trước thì ngắn hơn một chữ số (mục 17.9)
    private const string PropertyNumberFormat = "D5";
    private const char PropertyCodeSeparator = '-';

    public async Task<IReadOnlyList<string>> IssueAsync(IReadOnlyList<string> prefixes, CancellationToken cancellationToken)
    {
        // Cập nhật bộ đếm khoá dòng đến hết transaction; ngoài transaction thì máy khác cấp trùng được
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Cấp mã phải nằm trong RunInTransactionAsync.");
        }

        var nextNumbers = new Dictionary<string, long>(StringComparer.Ordinal);

        // Khoá theo thứ tự tiền tố cố định: hai transaction cùng cấp HD và PT không giữ khoá chéo nhau
        foreach (var group in prefixes.GroupBy(prefix => prefix, StringComparer.Ordinal).OrderBy(group => group.Key, StringComparer.Ordinal))
        {
            var count = group.Count();
            var lastValue = await ReserveAsync(group.Key, count, cancellationToken);
            nextNumbers[group.Key] = lastValue - count + 1;
        }

        // Trả mã theo đúng thứ tự xin; mỗi lần gặp lại một tiền tố thì lấy số kế tiếp
        var codes = new List<string>(prefixes.Count);
        foreach (var prefix in prefixes)
        {
            codes.Add(Format(prefix, nextNumbers[prefix]));
            nextNumbers[prefix]++;
        }

        return codes;
    }

    public async Task RegisterAsync(IReadOnlyList<string> prefixes, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        await dbContext.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO counters (prefix, last_value, created_at, updated_at)
            SELECT DISTINCT prefix, 0, {now}, {now} FROM unnest({prefixes.ToArray()}) AS prefix ORDER BY prefix
            ON CONFLICT (prefix) DO NOTHING
            """,
            cancellationToken);
    }

    public async Task ResetAsync(IReadOnlyList<string> prefixes, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var resetCount = await dbContext.Database.ExecuteSqlAsync(
            $"UPDATE counters SET last_value = 0, updated_at = {now} WHERE prefix = ANY({prefixes.ToArray()})",
            cancellationToken);

        if (resetCount != prefixes.Distinct(StringComparer.Ordinal).Count())
        {
            throw new InvalidOperationException($"Thiếu bộ đếm cho một trong các loại mã: {string.Join(", ", prefixes)}.");
        }
    }

    private async Task<long> ReserveAsync(string prefix, int count, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var lastValues = await dbContext.Database
            .SqlQuery<long>($"""
                UPDATE counters SET last_value = last_value + {count}, updated_at = {now}
                WHERE prefix = {prefix}
                RETURNING last_value AS "Value"
                """)
            .ToListAsync(cancellationToken);

        if (lastValues.Count == 0)
        {
            throw new InvalidOperationException($"Không có bộ đếm cho loại mã \"{prefix}\" trong bảng counters.");
        }

        return lastValues[0];
    }

    private static string Format(string prefix, long number) =>
        prefix + number.ToString(prefix.Contains(PropertyCodeSeparator) ? PropertyNumberFormat : NumberFormat, CultureInfo.InvariantCulture);
}
