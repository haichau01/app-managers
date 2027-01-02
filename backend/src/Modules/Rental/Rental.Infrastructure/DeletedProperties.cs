namespace Rental.Infrastructure;

/// <summary>Cách ghi tên khu đã xoá ở chỗ còn thấy nó: báo cáo, nhật ký, danh sách tài khoản (PF25).</summary>
internal static class DeletedProperties
{
    public const string NameSuffix = " (đã xoá)";

    /// <summary>Khu đã xoá hẳn: nhật ký còn, tên thì không.</summary>
    public const string UnknownName = "Nhà trọ đã xoá";
}
