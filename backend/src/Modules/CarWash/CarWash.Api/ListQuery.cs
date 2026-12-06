namespace CarWash.Api;

/// <summary>
/// Giới hạn chung của các danh sách theo trang. Trang quá lớn làm tràn phép tính bỏ qua dòng (lỗi 500); từ khoá quá dài
/// bắt cơ sở dữ liệu quét bảng với mẫu dài vô ích.
/// </summary>
internal static class ListQuery
{
    public const int MaxPage = 100_000;

    /// <summary>Bằng độ dài tối đa của tên khách, tên sản phẩm.</summary>
    public const int MaxSearchLength = 100;

    public static bool IsValidPage(int? page) => page is null or (>= 1 and <= MaxPage);

    public static bool IsValidSearch(string? search) => search is null || search.Length <= MaxSearchLength;
}
