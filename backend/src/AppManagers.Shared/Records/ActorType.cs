namespace AppManagers.Shared.Records;

/// <summary>Ai làm thay đổi được ghi nhật ký (mục 9.3, nhat_ky.nguon; T3, tài liệu 1.10).</summary>
public enum ActorType
{
    /// <summary>Người dùng đăng nhập trên app.</summary>
    User,

    /// <summary>Admin chạy lệnh trên máy chủ, ví dụ đặt lại mật khẩu.</summary>
    Admin,

    /// <summary>App tự làm, không do ai bấm.</summary>
    System,
}
