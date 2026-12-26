namespace AppManagers.Shared.Auth.Domain;

/// <summary>Vai trò, mục 2.1. Quyền rửa xe theo bảng 2.2, quyền phòng trọ theo mục 17.2.</summary>
public enum UserRole
{
    Owner,
    Cashier,

    /// <summary>Cấp cao nhất: đúng một tài khoản, tạo bằng lệnh trên máy chủ; có mọi quyền của chủ tiệm (mục 2.1, 2.2).</summary>
    SuperAdmin,

    /// <summary>Quản lý khu trọ: chỉ vào phòng trọ, không vào rửa xe (mục 17.2).</summary>
    PropertyManager,

    /// <summary>
    /// Quản trị: mọi quyền của cấp cao nhất ở cả rửa xe và nhà trọ, có thể nhiều tài khoản và tạo ngay trong app (mục 2.1).
    /// </summary>
    Administrator,
}
