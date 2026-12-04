namespace AppManagers.Shared.Records;

/// <summary>
/// Bộ đếm cho một loại mã (DH, HD, PT...), mục 9.3 bảng bo_dem. Tăng trong cùng transaction với bản ghi
/// dùng mã, không dùng SEQUENCE vì SEQUENCE bỏ số khi transaction lỗi (mục 16.2).
/// </summary>
public sealed class Counter
{
    private Counter()
    {
    }

    public long Id { get; private set; }

    public string Prefix { get; private set; } = null!;

    public long LastValue { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
