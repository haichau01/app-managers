namespace AppManagers.Shared.Backup;

/// <summary>Một phần tải, nạp riêng được của bản sao lưu (mục 4.11): rửa xe hoặc nhà trọ.</summary>
/// <param name="Name">Tên ở API và trong file, ví dụ "car-wash".</param>
/// <param name="FileNamePrefix">Đầu tên file người dùng thấy, ví dụ "rua-xe".</param>
/// <param name="DownloadAction">Việc ghi nhật ký khi tải phần này; lần tải gần nhất cũng đọc từ đây.</param>
public sealed record BackupModule(string Name, string FileNamePrefix, string DownloadAction);
