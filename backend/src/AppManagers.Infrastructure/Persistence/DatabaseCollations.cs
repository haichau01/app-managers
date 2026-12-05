using Microsoft.EntityFrameworkCore;

namespace AppManagers.Infrastructure.Persistence;

/// <summary>Collation dùng chung cho mọi module, tạo một lần trong cơ sở dữ liệu.</summary>
public static class DatabaseCollations
{
    /// <summary>
    /// So không phân biệt hoa thường nhưng vẫn phân biệt dấu: "nhớt" trùng "Nhớt", "Nhot" khác "Nhớt".
    /// Chỉ dùng cho chỉ mục không trùng tên; cột vẫn để collation mặc định để tìm kiếm, sắp xếp như thường.
    /// </summary>
    public const string CaseInsensitive = "case_insensitive";

    // ICU mức 2: so chữ cái và dấu, bỏ qua hoa thường. Không tất định là điều kiện để PostgreSQL coi hai chuỗi khác byte là bằng nhau
    private const string CaseInsensitiveLocale = "und-u-ks-level2";
    private const string IcuProvider = "icu";

    public static void Apply(ModelBuilder modelBuilder) =>
        modelBuilder.HasCollation(CaseInsensitive, locale: CaseInsensitiveLocale, provider: IcuProvider, deterministic: false);
}
