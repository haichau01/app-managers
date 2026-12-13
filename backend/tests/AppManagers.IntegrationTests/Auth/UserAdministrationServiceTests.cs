using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Common;
using AppManagers.Shared.Records;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.IntegrationTests.Auth;

/// <summary>Chủ tiệm quản lý người dùng (F37, M20, T28–T30) trên PostgreSQL thật.</summary>
public sealed class UserAdministrationServiceTests(MigratedDatabaseFixture database, PostgreSqlFixture postgreSql) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string NewPassword = "mat-khau-moi-123";

    private readonly AuthTestServices _auth = new(database);

    [Fact]
    public async Task CreatedCashierIsListedAndLogged()
    {
        var username = NewUsername();

        var userId = await CreateAsync(new CreateUserRequest($" {username.ToUpperInvariant()} ", "Trần", "Bình", AuthTestServices.Password, UserRole.Cashier));

        var listed = await ListAsync();
        var cashier = Assert.Single(listed, user => user.Id == userId);
        Assert.Equal(username, cashier.Username);
        Assert.Equal("Trần Bình", cashier.FullName);
        Assert.Equal(UserRole.Cashier, cashier.Role);
        Assert.Equal(UserStatus.Active, cashier.Status);
        Assert.Equal(1, await AuditLogCountAsync(userId, "CREATE_USER"));
        Assert.NotNull(await _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId()));
    }

    // T19: tên đăng nhập không phân biệt hoa thường, nên "Lan" trùng "lan"
    [Fact]
    public async Task TakenUsernameIsRejectedWhateverTheCase()
    {
        var existing = await _auth.CreateUserAsync();

        var exception = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateAsync(new CreateUserRequest(existing.ToUpperInvariant(), null, "Bình", AuthTestServices.Password, UserRole.Cashier)));

        Assert.Equal(UserErrors.UsernameTakenCode, exception.Code);
    }

    [Fact]
    public async Task ParallelCreatesWithOneUsernameAddOnlyOneUser()
    {
        var username = NewUsername();
        var request = new CreateUserRequest(username, null, "Bình", AuthTestServices.Password, UserRole.Cashier);

        var outcomes = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => CaptureCodeAsync(() => CreateAsync(request))));

        Assert.Equal(1, outcomes.Count(code => code is null));
        Assert.All(outcomes.Where(code => code is not null), code => Assert.Equal(UserErrors.UsernameTakenCode, code));
    }

    // TC F37: người bị khoá bị đăng xuất và không vào lại được
    [Fact]
    public async Task LockedUserIsSignedOutEverywhereAndCannotLogInAgain()
    {
        var ownerId = await _auth.FindUserIdAsync(await _auth.CreateUserAsync());
        var username = await _auth.CreateUserAsync();
        var userId = await _auth.FindUserIdAsync(username);
        var phone = await _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId());

        await _auth.UseAsync<UserAdministrationService>(service => service.LockAsync(ownerId, userId, TestContext.Current.CancellationToken));

        Assert.Null(await _auth.AuthenticateAsync(phone.SessionToken));
        var login = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId()));
        Assert.Equal("USER_LOCKED", login.Code);
        Assert.Equal(1, await AuditLogCountAsync(userId, "LOCK_USER"));
    }

    [Fact]
    public async Task UnlockedUserCanLogInAgain()
    {
        var ownerId = await _auth.FindUserIdAsync(await _auth.CreateUserAsync());
        var username = await _auth.CreateUserAsync();
        var userId = await _auth.FindUserIdAsync(username);
        await _auth.UseAsync<UserAdministrationService>(service => service.LockAsync(ownerId, userId, TestContext.Current.CancellationToken));

        await _auth.UseAsync<UserAdministrationService>(service => service.UnlockAsync(ownerId, userId, TestContext.Current.CancellationToken));

        Assert.NotNull(await _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId()));
        Assert.Equal(1, await AuditLogCountAsync(userId, "UNLOCK_USER"));
    }

    // T29
    [Fact]
    public async Task OwnerCannotLockDemoteOrResetThemselves()
    {
        var ownerId = await _auth.FindUserIdAsync(await _auth.CreateUserAsync());

        var codes = new[]
        {
            await CaptureCodeAsync(() => _auth.UseAsync<UserAdministrationService>(service => service.LockAsync(ownerId, ownerId, TestContext.Current.CancellationToken))),
            await CaptureCodeAsync(() => UpdateAsync(ownerId, ownerId, new UpdateUserRequest("Nguyễn", "Thử", UserRole.Cashier))),
            await CaptureCodeAsync(() => _auth.UseAsync<PasswordService>(service => service.ResetUserPasswordAsync(ownerId, ownerId, NewPassword, TestContext.Current.CancellationToken))),
        };

        Assert.All(codes, code => Assert.Equal(UserErrors.CannotChangeSelfCode, code));
    }

    [Fact]
    public async Task OwnerCanRenameThemselves()
    {
        var ownerId = await _auth.FindUserIdAsync(await _auth.CreateUserAsync());

        await UpdateAsync(ownerId, ownerId, new UpdateUserRequest(null, " Lan ", UserRole.Owner));

        var owner = Assert.Single(await ListAsync(), user => user.Id == ownerId);
        Assert.Equal("Lan", owner.FullName);
        Assert.Equal(1, await AuditLogCountAsync(ownerId, "UPDATE_USER"));
    }

    // Người thao tác vừa bị khoá hay hạ vai trò trong lúc chờ khoá dòng thì không làm tiếp được (kiểm tra lại sau khi khoá).
    // Thu ngân thao tác là cách giả lập người đó đã mất quyền chủ tiệm
    [Fact]
    public async Task ActorWhoIsNoLongerAnActiveOwnerIsRefused()
    {
        var ownerId = await _auth.FindUserIdAsync(await _auth.CreateUserAsync());
        var cashierName = await _auth.CreateUserAsync();
        await _auth.MakeCashierAsync(cashierName);
        var cashierId = await _auth.FindUserIdAsync(cashierName);

        string?[] codes =
        [
            await CaptureCodeAsync(() => UpdateAsync(cashierId, ownerId, new UpdateUserRequest("Nguyễn", "Thử", UserRole.Cashier))),
            await CaptureCodeAsync(() => _auth.UseAsync<UserAdministrationService>(service => service.LockAsync(cashierId, ownerId, TestContext.Current.CancellationToken))),
            await CaptureCodeAsync(() => _auth.UseAsync<UserAdministrationService>(service => service.UnlockAsync(cashierId, ownerId, TestContext.Current.CancellationToken))),
            await CaptureCodeAsync(() => _auth.UseAsync<PasswordService>(service => service.ResetUserPasswordAsync(cashierId, ownerId, NewPassword, TestContext.Current.CancellationToken))),
        ];

        Assert.All(codes, code => Assert.Equal(UserErrors.NoLongerOwnerCode, code));
        Assert.Equal(0, await AuditLogCountAsync(ownerId, "UPDATE_USER"));
    }

    // Bảng 2.2 (1.37): chỉ cấp cao nhất đổi vai trò. Chủ tiệm hạ được chủ tiệm khác thì sau đó đặt lại được mật khẩu người đó
    [Fact]
    public async Task OwnerCannotChangeRolesOrResetAnotherOwner()
    {
        var actorId = await CreateWithRoleAsync(_auth, UserRole.Owner);
        var otherOwnerId = await CreateWithRoleAsync(_auth, UserRole.Owner);
        var cashierId = await CreateWithRoleAsync(_auth, UserRole.Cashier);

        string?[] codes =
        [
            await CaptureCodeAsync(() => UpdateAsync(actorId, cashierId, new UpdateUserRequest("Trần", "Bình", UserRole.Owner))),
            await CaptureCodeAsync(() => UpdateAsync(actorId, otherOwnerId, new UpdateUserRequest("Trần", "Bình", UserRole.Cashier))),
            await CaptureCodeAsync(() => ResetPasswordAsync(actorId, otherOwnerId)),
        ];
        await UpdateAsync(actorId, otherOwnerId, new UpdateUserRequest("Trần", "Bình", UserRole.Owner));

        Assert.All(codes, code => Assert.Equal(UserErrors.NoLongerOwnerCode, code));
        Assert.Equal(0, await AuditLogCountAsync(otherOwnerId, "RESET_PASSWORD"));
        var users = await ListAsync();
        Assert.Equal((UserRole.Owner, "Trần Bình"), users.Where(user => user.Id == otherOwnerId).Select(user => (user.Role, user.FullName)).Single());
        Assert.Equal(UserRole.Cashier, users.Single(user => user.Id == cashierId).Role);
    }

    [Fact]
    public async Task SuperAdminResetsAnOwnersPassword()
    {
        var superAdminId = await SuperAdminIdAsync();
        var username = await _auth.CreateUserAsync();

        await ResetPasswordAsync(superAdminId, await _auth.FindUserIdAsync(username));

        Assert.NotNull(await _auth.LoginAsync(username, NewPassword, AuthTestServices.NewInstallationId()));
    }

    // T28: còn chủ tiệm khác thì hạ được một chủ tiệm
    [Fact]
    public async Task SuperAdminCanDemoteAnOwnerWhenOneRemains()
    {
        var actorId = await SuperAdminIdAsync();
        await _auth.CreateUserAsync();
        var otherOwnerId = await _auth.FindUserIdAsync(await _auth.CreateUserAsync());

        await UpdateAsync(actorId, otherOwnerId, new UpdateUserRequest("Trần", "Bình", UserRole.Cashier));

        var demoted = Assert.Single(await ListAsync(), user => user.Id == otherOwnerId);
        Assert.Equal(UserRole.Cashier, demoted.Role);
    }

    // Mục 11 thiết kế source base: hai chủ tiệm khoá nhau cùng lúc vẫn còn một người. Lặp vài lần để không đỗ may.
    // Người chờ khoá dòng thấy mình đã bị khoá nên bị từ chối; LAST_OWNER là chốt chặn thứ hai của T28
    [Fact]
    public async Task TwoOwnersLockingEachOtherAtOnceLeaveOneActiveOwner()
    {
        for (var round = 0; round < 5; round++)
        {
            await using var auth = new AuthTestServices(await FreshDatabaseAsync());
            var firstId = await auth.FindUserIdAsync(await auth.CreateUserAsync());
            var secondId = await auth.FindUserIdAsync(await auth.CreateUserAsync());

            var outcomes = await Task.WhenAll(
                CaptureCodeAsync(() => auth.UseAsync<UserAdministrationService>(service => service.LockAsync(firstId, secondId, TestContext.Current.CancellationToken))),
                CaptureCodeAsync(() => auth.UseAsync<UserAdministrationService>(service => service.LockAsync(secondId, firstId, TestContext.Current.CancellationToken))));

            Assert.Equal(1, outcomes.Count(code => code is null));
            Assert.Contains(outcomes, code => code is UserErrors.NoLongerOwnerCode or UserErrors.LastOwnerCode);
            var activeOwners = await auth.QueryAsync(dbContext => dbContext.Set<User>()
                .CountAsync(user => user.Role == UserRole.Owner && user.Status == UserStatus.Active, TestContext.Current.CancellationToken));
            Assert.Equal(1, activeOwners);
        }
    }

    // T30, mục 9.3: đặt lại mật khẩu kết thúc mọi phiên, xoá khoá tạm
    [Fact]
    public async Task OwnerResetEndsSessionsAndTheNewPasswordWorks()
    {
        var ownerId = await _auth.FindUserIdAsync(await _auth.CreateUserAsync());
        var username = await _auth.CreateUserAsync();
        await _auth.MakeCashierAsync(username);
        var userId = await _auth.FindUserIdAsync(username);
        var phone = await _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId());

        await ResetPasswordAsync(ownerId, userId);

        Assert.Null(await _auth.AuthenticateAsync(phone.SessionToken));
        Assert.NotNull(await _auth.LoginAsync(username, NewPassword, AuthTestServices.NewInstallationId()));
        Assert.Equal(1, await AuditLogCountAsync(userId, "RESET_PASSWORD"));
    }

    // Bảng 2.2 (sửa ở 1.33): chủ tiệm chỉ tạo mới được thu ngân; cấp cao nhất tạo cả chủ tiệm
    [Fact]
    public async Task OwnerCannotCreateAnOwnerButSuperAdminCan()
    {
        var ownerRequest = new CreateUserRequest(NewUsername(), null, "Bình", AuthTestServices.Password, UserRole.Owner);

        var ownerCode = await CaptureCodeAsync(() => CreateAsync(_auth, UserRole.Owner, ownerRequest));
        var userId = await CreateAsync(_auth, UserRole.SuperAdmin, ownerRequest);

        Assert.Equal(UserErrors.NoLongerOwnerCode, ownerCode);
        Assert.Equal(UserRole.Owner, Assert.Single(await ListAsync(), user => user.Id == userId).Role);
    }

    // Mục 2.1: không tạo, không đổi vai trò sang cấp cao nhất, quản lý khu ở trang quản trị rửa xe
    [Theory]
    [InlineData(UserRole.SuperAdmin)]
    [InlineData(UserRole.PropertyManager)]
    public async Task RolesOutsideTheShopCannotBeGivenHere(UserRole role)
    {
        var ownerId = await _auth.FindUserIdAsync(await _auth.CreateUserAsync());
        var cashierId = await CreateWithRoleAsync(_auth, UserRole.Cashier);

        string?[] codes =
        [
            await CaptureCodeAsync(() => CreateAsync(_auth, UserRole.SuperAdmin, new CreateUserRequest(NewUsername(), null, "Bình", AuthTestServices.Password, role))),
            await CaptureCodeAsync(() => UpdateAsync(ownerId, cashierId, new UpdateUserRequest(null, "Bình", role))),
        ];

        Assert.All(codes, code => Assert.Equal(UserErrors.NoLongerOwnerCode, code));
    }

    // Bảng 2.2: trang quản trị rửa xe không thấy cấp cao nhất, quản lý khu; chạm tới thì như không có
    [Fact]
    public async Task AccountsOutsideTheShopAreHiddenAndNotFound()
    {
        await using var auth = new AuthTestServices(await FreshDatabaseAsync());
        var ownerId = await auth.FindUserIdAsync(await auth.CreateUserAsync());
        var superAdminId = await CreateWithRoleAsync(auth, UserRole.SuperAdmin);
        var managerId = await CreateWithRoleAsync(auth, UserRole.PropertyManager);

        var codes = new List<string?>();
        foreach (var targetId in new[] { superAdminId, managerId })
        {
            codes.Add(await CaptureCodeAsync(() => auth.UseAsync<UserAdministrationService>(service =>
                service.UpdateAsync(ownerId, targetId, new UpdateUserRequest(null, "Bình", UserRole.Cashier), TestContext.Current.CancellationToken))));
            codes.Add(await CaptureCodeAsync(() => auth.UseAsync<UserAdministrationService>(service => service.LockAsync(ownerId, targetId, TestContext.Current.CancellationToken))));
            codes.Add(await CaptureCodeAsync(() => auth.UseAsync<UserAdministrationService>(service => service.UnlockAsync(ownerId, targetId, TestContext.Current.CancellationToken))));
            codes.Add(await CaptureCodeAsync(() => auth.UseAsync<PasswordService>(service =>
                service.ResetUserPasswordAsync(ownerId, targetId, NewPassword, TestContext.Current.CancellationToken))));
        }

        IReadOnlyList<UserSummary> listed = [];
        await auth.UseAsync<UserAdministrationService>(async service => listed = await service.ListAsync(TestContext.Current.CancellationToken));
        Assert.All(codes, code => Assert.Equal(UserErrors.UserNotFoundCode, code));
        Assert.Equal([ownerId], listed.Select(user => user.Id));
    }

    // Kế hoạch phòng trọ L6: cấp cao nhất quản lý được chủ tiệm, nhưng vẫn không khoá được chủ tiệm cuối cùng (T28)
    [Fact]
    public async Task SuperAdminManagesOwnersButCannotLockTheLastOne()
    {
        await using var auth = new AuthTestServices(await FreshDatabaseAsync());
        var superAdminId = await CreateWithRoleAsync(auth, UserRole.SuperAdmin);
        var firstOwnerId = await auth.FindUserIdAsync(await auth.CreateUserAsync());
        var lastOwnerId = await auth.FindUserIdAsync(await auth.CreateUserAsync());

        await auth.UseAsync<UserAdministrationService>(service => service.LockAsync(superAdminId, firstOwnerId, TestContext.Current.CancellationToken));
        var lastOwnerCode = await CaptureCodeAsync(() =>
            auth.UseAsync<UserAdministrationService>(service => service.LockAsync(superAdminId, lastOwnerId, TestContext.Current.CancellationToken)));

        Assert.Equal(UserErrors.LastOwnerCode, lastOwnerCode);
    }

    [Fact]
    public async Task UnknownUserIsNotFound()
    {
        var ownerId = await _auth.FindUserIdAsync(await _auth.CreateUserAsync());

        var code = await CaptureCodeAsync(() => _auth.UseAsync<UserAdministrationService>(service => service.LockAsync(ownerId, long.MaxValue, TestContext.Current.CancellationToken)));

        Assert.Equal("USER_NOT_FOUND", code);
    }

    public ValueTask DisposeAsync() => _auth.DisposeAsync();

    private static string NewUsername() => $"user{Guid.NewGuid():N}"[..20];

    // Đếm chủ tiệm cần cơ sở dữ liệu chỉ có người dùng của test này
    private async Task<MigratedDatabaseFixture> FreshDatabaseAsync()
    {
        var fresh = new MigratedDatabaseFixture(postgreSql);
        await fresh.InitializeAsync();
        return fresh;
    }

    private Task<long> CreateAsync(CreateUserRequest request) => CreateAsync(_auth, UserRole.Owner, request);

    private static async Task<long> CreateAsync(AuthTestServices auth, UserRole actorRole, CreateUserRequest request)
    {
        long userId = 0;
        await auth.UseAsync<UserAdministrationService>(async service =>
            userId = await service.CreateAsync(actorRole, request, TestContext.Current.CancellationToken));
        return userId;
    }

    private static async Task<long> CreateWithRoleAsync(AuthTestServices auth, UserRole role)
    {
        var username = await auth.CreateUserAsync();
        await auth.SetRoleAsync(username, role);
        return await auth.FindUserIdAsync(username);
    }

    private Task UpdateAsync(long actorUserId, long userId, UpdateUserRequest request) =>
        _auth.UseAsync<UserAdministrationService>(service => service.UpdateAsync(actorUserId, userId, request, TestContext.Current.CancellationToken));

    private Task ResetPasswordAsync(long actorUserId, long userId) =>
        _auth.UseAsync<PasswordService>(service => service.ResetUserPasswordAsync(actorUserId, userId, NewPassword, TestContext.Current.CancellationToken));

    // Cơ sở dữ liệu chỉ cho một cấp cao nhất, các test trong lớp dùng chung
    private async Task<long> SuperAdminIdAsync()
    {
        var existing = await _auth.QueryAsync(dbContext => dbContext.Set<User>()
            .Where(user => user.Role == UserRole.SuperAdmin)
            .Select(user => user.Id)
            .ToListAsync(TestContext.Current.CancellationToken));
        return existing.Count == 0 ? await CreateWithRoleAsync(_auth, UserRole.SuperAdmin) : existing[0];
    }

    private async Task<IReadOnlyList<UserSummary>> ListAsync()
    {
        IReadOnlyList<UserSummary> users = [];
        await _auth.UseAsync<UserAdministrationService>(async service => users = await service.ListAsync(TestContext.Current.CancellationToken));
        return users;
    }

    private static async Task<string?> CaptureCodeAsync(Func<Task> work)
    {
        try
        {
            await work();
            return null;
        }
        catch (BusinessRuleException exception)
        {
            return exception.Code;
        }
    }

    private Task<int> AuditLogCountAsync(long userId, string action) =>
        _auth.QueryAsync(dbContext => dbContext.Set<AuditLog>()
            .CountAsync(log => log.EntityType == "users" && log.EntityId == userId && log.Action == action, TestContext.Current.CancellationToken));
}
