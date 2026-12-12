namespace Rental.Application.Cashbook;

/// <param name="Kind">EXPENSE, OTHER_IN hoặc FUND_TRANSFER.</param>
/// <param name="ToFundId">Chỉ dùng khi chuyển quỹ.</param>
/// <param name="Description">Bắt buộc với phiếu thu, chi; chuyển quỹ để trống thì máy chủ tự ghi.</param>
/// <param name="OccurredAt">Trống là lúc máy chủ nhận.</param>
public sealed record FundEntryInput(
    string? IdempotencyKey,
    string? Kind,
    long? Amount,
    long? FundId,
    long? ToFundId,
    string? Description,
    DateTimeOffset? OccurredAt);

public sealed record FundEntryReference(long Id, string Code);

public sealed record FundEntryFilter(DateOnly? From, DateOnly? To, long? FundId, string? Kind, int? Page, int? PageSize);

public sealed record FundEntryQuery(
    long PropertyId, DateTimeOffset? FromInclusive, DateTimeOffset? ToExclusive, long? FundId, string? Kind, int Page, int PageSize);

public sealed record FundEntryPage(IReadOnlyList<FundEntryListItem> Items, int TotalCount, int Page, int PageSize);

/// <param name="Direction">IN hoặc OUT.</param>
/// <param name="Status">ACTIVE hoặc CANCELLED.</param>
public sealed record FundEntryListItem(
    long Id,
    string Code,
    string Kind,
    string Direction,
    string FundName,
    long Amount,
    DateTimeOffset OccurredAt,
    string Description,
    string Status);

/// <param name="IsBetweenProperties">Chuyển quỹ với khu khác: chỉ cấp cao nhất huỷ được.</param>
/// <param name="CounterpartFundName">Quỹ bên kia của lần chuyển. Null khi là quỹ của khu khác mà người xem không được thấy.</param>
public sealed record FundEntryDetail(
    long Id,
    string Code,
    string Kind,
    string Direction,
    string FundName,
    bool IsBetweenProperties,
    string? CounterpartFundName,
    string? CounterpartPropertyName,
    string? CounterpartCode,
    long Amount,
    DateTimeOffset OccurredAt,
    string Description,
    string CreatedByName,
    DateTimeOffset CreatedAt,
    string Status,
    string? CancelReason,
    string? CancelledByName,
    DateTimeOffset? CancelledAt);
