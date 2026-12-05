using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Common;
using AppManagers.Shared.Settings.Domain;

namespace AppManagers.Shared.Settings.Application;

/// <summary>
/// Lệnh init (T2): tạo thông tin tiệm, chủ tiệm đầu tiên và dữ liệu ban đầu của mọi module (mục 9.5) trong một transaction.
/// Chỉ chạy được khi cơ sở dữ liệu chưa có người dùng và chưa có thông tin tiệm.
/// </summary>
public sealed class ShopInitializer(
    IUnitOfWork unitOfWork,
    IRowLocks rowLocks,
    IUserRepository users,
    IShopSettingsRepository shopSettings,
    IPasswordHasher passwordHasher,
    IAuditLogger auditLogger,
    IEnumerable<IInitialDataSeeder> seeders,
    TimeProvider timeProvider)
{
    // Không phải mã chống trùng của người dùng: dùng chung cơ chế khoá đó làm khoá riêng cho lệnh init.
    // Hai lần chạy init cùng lúc thì lần sau chờ lần trước xong rồi mới kiểm tra "đã có dữ liệu chưa"
    private const string InitLockScope = "app.init";
    private const string InitLockKey = "init";

    public const string AlreadyInitializedCode = "ALREADY_INITIALIZED";

    /// <returns>Id của chủ tiệm đầu tiên.</returns>
    public Task<long> InitializeAsync(InitializeShopRequest request, CancellationToken cancellationToken)
    {
        // Kiểm tra trước khi băm: sau khi băm không biết mật khẩu dài bao nhiêu
        User.EnsurePasswordAllowed(request.OwnerPassword);
        var passwordHash = passwordHasher.Hash(request.OwnerPassword);

        return unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                // Tạo entity trước: dữ liệu nhập sai thì báo lỗi đó, không báo "đã khởi tạo"
                var now = timeProvider.GetUtcNow();
                var shop = ShopSettings.Create(request.ShopName, now);
                var owner = User.CreateOwner(request.OwnerUsername, request.OwnerLastName, request.OwnerFirstName, passwordHash, now);

                await rowLocks.LockIdempotencyKeyAsync(InitLockScope, InitLockKey, transactionToken);
                await EnsureNotInitializedAsync(transactionToken);

                shopSettings.Add(shop);
                users.Add(owner);

                // Lưu để có id ghi vào nhật ký
                await unitOfWork.SaveChangesAsync(transactionToken);
                auditLogger.Log(ShopSettingsAudit.CreateShopSettingsAction, ShopSettingsAudit.ShopSettingsTable, shop.Id, null, new { shop.Name });
                UserAudit.LogCreated(auditLogger, owner);

                foreach (var seeder in seeders)
                {
                    await seeder.SeedAsync(transactionToken);
                }

                return owner.Id;
            },
            cancellationToken);
    }

    private async Task EnsureNotInitializedAsync(CancellationToken cancellationToken)
    {
        if (await users.AnyAsync(cancellationToken) || await shopSettings.ExistsAsync(cancellationToken))
        {
            throw new BusinessRuleException(
                BusinessRuleKind.Conflict,
                AlreadyInitializedCode,
                "Cơ sở dữ liệu đã có người dùng hoặc thông tin tiệm; init chỉ chạy một lần trên cơ sở dữ liệu mới.");
        }
    }
}
