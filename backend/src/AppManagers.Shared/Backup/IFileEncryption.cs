namespace AppManagers.Shared.Backup;

/// <summary>Mã hoá file bằng mật khẩu. Không để lại mật khẩu hay nội dung chưa mã hoá trên máy chủ (mục 11.3).</summary>
public interface IFileEncryption
{
    /// <param name="writeContentAsync">Ghi nội dung chưa mã hoá vào luồng được đưa; không giữ cả file trong bộ nhớ.</param>
    Task EncryptAsync(
        Func<Stream, CancellationToken, Task> writeContentAsync,
        string password,
        Stream destination,
        CancellationToken cancellationToken);

    /// <summary>
    /// Giải mã rồi đưa nội dung cho <paramref name="readContentAsync"/> đọc đến hết. Chỉ khi hàm này trả kết quả mới chắc file
    /// nguyên vẹn: trước đó nội dung đã đọc có thể thuộc file bị cắt hoặc bị sửa, nên chưa được ghi gì không huỷ được.
    /// Sai mật khẩu hay file hỏng thì báo <see cref="BackupImportErrors.FileUnreadable"/>.
    /// </summary>
    Task<TResult> DecryptAsync<TResult>(
        Stream encrypted,
        string password,
        Func<Stream, CancellationToken, Task<TResult>> readContentAsync,
        CancellationToken cancellationToken);
}
