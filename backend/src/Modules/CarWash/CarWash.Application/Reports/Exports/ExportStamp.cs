using System.Globalization;
using AppManagers.Shared.Common;
using AppManagers.Shared.Settings.Application;

namespace CarWash.Application.Reports.Exports;

/// <summary>Tên tiệm, lúc lập và người lập ở đầu mọi file (mục 10.1).</summary>
public sealed record ExportStamp(string? ShopName, DateTimeOffset CreatedAt, string CreatedByName)
{
    public DateOnly Today => VietnamClock.DateOf(CreatedAt);

    public string CreatedLine =>
        string.Create(CultureInfo.InvariantCulture, $"Lập lúc {VietnamClock.LocalTimeOf(CreatedAt):dd/MM/yyyy HH:mm}, người lập: {CreatedByName}");

    public static string PeriodLine(DateOnly from, DateOnly to) =>
        string.Create(CultureInfo.InvariantCulture, $"Từ ngày {from:dd/MM/yyyy} đến ngày {to:dd/MM/yyyy}");

    /// <summary>Phần ngày trong tên file, như BaoCaoQuy_2026-12-01_2026-12-01 (mục 10.1).</summary>
    public static string FileDate(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}

public sealed class ExportStamps(ShopSettingsService shopSettings, TimeProvider timeProvider)
{
    public async Task<ExportStamp> CreateAsync(string createdByName, CancellationToken cancellationToken)
    {
        var shop = await shopSettings.GetAsync(cancellationToken);
        return new ExportStamp(shop?.Name, timeProvider.GetUtcNow(), createdByName);
    }
}
