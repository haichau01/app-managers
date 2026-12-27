
namespace CarWash.Application.Cashbook;

/// <summary>
/// Form M14. <see cref="FundId"/> là quỹ nhận tiền (thu), quỹ trả tiền (chi) hoặc quỹ chuyển đi; <see cref="ToFundId"/> chỉ
/// có khi chuyển quỹ; <see cref="ExpenseTypeId"/> chỉ có khi chi, bản app cũ không gửi. Thiếu <see cref="OccurredAt"/> thì lấy giờ máy chủ; có là ghi lùi ngày.
/// </summary>
public sealed record ManualFundEntryInput(
    string IdempotencyKey,
    string Kind,
    long Amount,
    long FundId,
    long? ToFundId,
    long? ExpenseTypeId,
    string? Description,
    DateTimeOffset? OccurredAt);

/// <summary>Phiếu vừa ghi hoặc đã ghi từ lần gửi trước cùng mã chống trùng. Chuyển quỹ trả dòng chiều chi.</summary>
public sealed record ManualFundEntryResult(long Id, string Code);

/// <summary>Loại phiếu tạo tay ở M14, như API nhận (từ vựng, phần "Giá trị enum").</summary>
public static class ManualFundEntryKinds
{
    public const string OtherIn = FundEntryKinds.OtherIn;
    public const string OtherOut = FundEntryKinds.OtherOut;
    public const string FundTransfer = FundEntryKinds.FundTransfer;

    public static bool IsKnown(string kind) => kind is OtherIn or OtherOut or FundTransfer;
}
