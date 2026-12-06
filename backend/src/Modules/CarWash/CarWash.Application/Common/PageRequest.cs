namespace CarWash.Application.Common;

/// <summary>
/// Trang cần lấy của một danh sách: số trang từ 1 và số dòng mỗi trang. Máy tính gửi số dòng vừa một màn (8.4),
/// điện thoại dùng <see cref="DefaultSize"/>.
/// </summary>
public sealed record PageRequest(int Page, int Size)
{
    public const int DefaultSize = 50;

    public int Skip => (Page - 1) * Size;
}
