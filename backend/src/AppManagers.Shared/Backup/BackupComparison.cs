namespace AppManagers.Shared.Backup;

/// <summary>Kết quả so file với dữ liệu đang có (mục 4.11, bảng kết quả).</summary>
public enum BackupOutcome
{
    FileNewer,
    UpToDate,
    Diverged,
    Unusable,
}

/// <summary>Kết quả kiểm tra một file: giờ tạo, tên tiệm trong file và từng phần (M26).</summary>
public sealed record BackupComparison(string ShopName, DateTimeOffset FileCreatedAt, IReadOnlyList<ModuleComparison> Modules);

/// <param name="UnusableReason">Mã lỗi khi <see cref="BackupOutcome.Unusable"/>.</param>
/// <param name="SystemDataUntil">Lần ghi gần nhất của phần này trên hệ thống; null khi chưa có dữ liệu.</param>
/// <param name="MismatchedUsernames">Tài khoản cùng số mà là hai người khác nhau.</param>
public sealed record ModuleComparison(
    string Module,
    BackupOutcome Outcome,
    string? UnusableReason,
    DateTimeOffset? SystemDataUntil,
    IReadOnlyList<RecordGroupComparison> Groups,
    IReadOnlyList<string> AddedAccounts,
    IReadOnlyList<string> ChangedAccounts,
    IReadOnlyList<string> MismatchedUsernames)
{
    public static ModuleComparison Unusable(string module, string reason, IReadOnlyList<string>? mismatchedUsernames = null) =>
        new(module, BackupOutcome.Unusable, reason, null, [], [], [], mismatchedUsernames ?? []);
}

/// <param name="Name">Loại bản ghi, ví dụ "orders"; "other" là các bảng còn lại.</param>
/// <param name="OnlyInSystem">Số bản ghi chỉ có hoặc mới hơn ở hệ thống.</param>
/// <param name="OnlyInFile">Số bản ghi chỉ có hoặc mới hơn ở file.</param>
/// <param name="SystemCodes">Mã đơn, mã phiếu để đối chiếu khi rẽ nhánh; nhiều quá thì chỉ lấy phần đầu.</param>
public sealed record RecordGroupComparison(
    string Name,
    long Added,
    long Updated,
    long OnlyInSystem,
    long OnlyInFile,
    IReadOnlyList<string> SystemCodes,
    IReadOnlyList<string> FileCodes);
