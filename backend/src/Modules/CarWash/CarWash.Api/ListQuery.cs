using CarWash.Application.Common;

namespace CarWash.Api;

/// <summary>
/// Giới hạn chung của các danh sách theo trang. Trang quá lớn làm tràn phép tính bỏ qua dòng (lỗi 500); từ khoá quá dài
/// bắt cơ sở dữ liệu quét bảng với mẫu dài vô ích; trang quá nhiều dòng làm máy chủ chậm.
/// </summary>
internal static class ListQuery
{
    public const int MaxPage = 100_000;

    /// <summary>Đủ cho màn máy tính cao nhất (8.4).</summary>
    public const int MaxPageSize = 100;

    /// <summary>Bằng độ dài tối đa của tên khách, tên hàng hoá.</summary>
    public const int MaxSearchLength = 100;

    public static readonly string PageRule = $"trang từ 1 đến {MaxPage}, mỗi trang 1 đến {MaxPageSize} dòng";

    public static bool IsValidPage(int? page, int? pageSize) =>
        (page is null or (>= 1 and <= MaxPage)) && (pageSize is null or (>= 1 and <= MaxPageSize));

    public static PageRequest PageOf(int? page, int? pageSize) => new(page ?? 1, pageSize ?? PageRequest.DefaultSize);

    public static bool IsValidSearch(string? search) => search is null || search.Length <= MaxSearchLength;
}
