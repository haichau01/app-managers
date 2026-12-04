namespace AppManagers.Shared.Abstractions;

/// <summary>
/// Dữ liệu ban đầu của một module (mục 9.5), nạp một lần bởi lệnh init, trong cùng transaction với chủ tiệm đầu tiên.
/// Phần chung không biết module nên chỉ gọi lần lượt các seeder đã đăng ký (mục 1 thiết kế source base).
/// </summary>
public interface IInitialDataSeeder
{
    Task SeedAsync(CancellationToken cancellationToken);
}
