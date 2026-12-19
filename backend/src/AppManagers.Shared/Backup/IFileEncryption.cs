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
}
