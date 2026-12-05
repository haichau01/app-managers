using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Common;

namespace AppManagers.Shared.Auth.Application;

/// <summary>Đăng nhập (F01, M01): kiểm tra mật khẩu, đếm lần sai, mở phiên trên thiết bị, ghi nhật ký (mục 11.5).</summary>
public sealed class LoginService(
    IUnitOfWork unitOfWork,
    IRowLocks rowLocks,
    IUserRepository users,
    IDeviceRepository devices,
    IUserSessionRepository sessions,
    ICodeGenerator codeGenerator,
    IPasswordHasher passwordHasher,
    ISessionTokens sessionTokens,
    UnknownUsernameAttempts unknownUsernameAttempts,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    public const string InvalidCredentialsCode = "INVALID_CREDENTIALS";
    public const string TemporarilyLockedCode = "LOGIN_TEMPORARILY_LOCKED";
    public const string LockedByOwnerCode = "USER_LOCKED";
    public const string InvalidInstallationIdCode = "INVALID_INSTALLATION_ID";

    // Khoá theo mã cài đặt (bậc 1): hai lần đăng nhập đầu tiên cùng lúc trên một máy không tạo hai thiết bị
    private const string DeviceLockScope = "auth.device";

    public async Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        // Mã cài đặt do app sinh; sai dạng là lỗi của app, không phải người dùng gõ sai
        if (!Device.IsValidInstallationId(request.InstallationId))
        {
            throw new BusinessRuleException(BusinessRuleKind.Invalid, InvalidInstallationIdCode, "Mã cài đặt của máy không đúng dạng.");
        }

        var normalizedRequest = request with { InstallationId = Device.NormalizeInstallationId(request.InstallationId) };

        // Lần sai phải được lưu rồi mới báo lỗi, nên transaction trả kết quả thay vì ném lỗi bên trong
        var attempt = await unitOfWork.RunInTransactionAsync(token => AttemptAsync(normalizedRequest, token), cancellationToken);

        // Đếm sau khi transaction xong: chạy lại vì deadlock không được đếm hai lần
        var outcome = attempt.Outcome == LoginOutcome.UnknownUsername
            ? RecordUnknownUsernameFailure(normalizedRequest.Username)
            : attempt.Outcome;

        return outcome switch
        {
            LoginOutcome.SignedIn => attempt.Result!,
            LoginOutcome.TemporarilyLocked => throw TemporarilyLockedError(),
            LoginOutcome.LockedByOwner => throw new BusinessRuleException(
                BusinessRuleKind.Forbidden,
                LockedByOwnerCode,
                "Tài khoản đã bị khoá, liên hệ chủ tiệm."),
            _ => throw new BusinessRuleException(
                BusinessRuleKind.Invalid,
                InvalidCredentialsCode,
                "Tên đăng nhập hoặc mật khẩu không đúng."),
        };
    }

    /// <summary>Câu khoá tạm của M01; đổi mật khẩu sai nhiều lần cũng báo câu này (T22).</summary>
    internal static BusinessRuleException TemporarilyLockedError() =>
        new(
            BusinessRuleKind.Forbidden,
            TemporarilyLockedCode,
            $"Đã nhập sai {User.MaxFailedLogins} lần. Thử lại sau {User.TemporaryLockMinutes} phút hoặc nhờ đặt lại mật khẩu.");

    private LoginOutcome RecordUnknownUsernameFailure(string username)
    {
        var isNowLocked = unknownUsernameAttempts.RecordFailure(User.NormalizeUsername(username));
        return isNowLocked ? LoginOutcome.TemporarilyLocked : LoginOutcome.WrongCredentials;
    }

    private async Task<LoginAttempt> AttemptAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        // Mật khẩu dài hơn mức cho phép không thể đúng; không băm để không tốn công máy chủ
        if (request.Password.Length is 0 or > User.MaxPasswordLength)
        {
            return LoginAttempt.Failed(LoginOutcome.WrongCredentials);
        }

        await rowLocks.LockNamedAsync(DeviceLockScope, request.InstallationId, cancellationToken);
        var username = User.NormalizeUsername(request.Username);
        var user = await users.FindByUsernameForUpdateAsync(username, cancellationToken);
        if (user is null)
        {
            // T23: tên không có thật cũng bị khoá tạm sau 5 lần sai, như tên có thật
            if (unknownUsernameAttempts.IsLocked(username))
            {
                return LoginAttempt.Failed(LoginOutcome.TemporarilyLocked);
            }

            // Băm cho tốn thời gian như khi tên có thật, để không đoán được tên nào có thật qua tốc độ trả lời (F01)
            passwordHasher.Hash(request.Password);
            return LoginAttempt.Failed(LoginOutcome.UnknownUsername);
        }

        var now = timeProvider.GetUtcNow();

        // Đang khoá tạm thì không thử mật khẩu, kể cả mật khẩu đúng (M01)
        if (user.IsTemporarilyLocked(now))
        {
            return LoginAttempt.Failed(LoginOutcome.TemporarilyLocked);
        }

        var passwordCheck = passwordHasher.Verify(user.PasswordHash, request.Password);
        if (passwordCheck == PasswordCheck.Wrong)
        {
            var isNowLocked = UserAudit.RecordFailedLogin(auditLogger, user, now);
            return LoginAttempt.Failed(isNowLocked ? LoginOutcome.TemporarilyLocked : LoginOutcome.WrongCredentials);
        }

        // T4: chỉ báo "đã bị khoá" khi mật khẩu đúng, để người lạ không dò được tên đăng nhập có thật
        if (user.IsLockedByOwner)
        {
            return LoginAttempt.Failed(LoginOutcome.LockedByOwner);
        }

        user.RecordSuccessfulLogin(now);
        if (passwordCheck == PasswordCheck.CorrectButHashOutdated)
        {
            user.ReplacePasswordHash(passwordHasher.Hash(request.Password), now);
        }

        var result = await OpenSessionAsync(user, request, now, cancellationToken);
        return LoginAttempt.SignedIn(result);
    }

    private async Task<LoginResult> OpenSessionAsync(User user, LoginRequest request, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var device = await devices.FindByInstallationIdAsync(request.InstallationId, cancellationToken)
            ?? await RegisterDeviceAsync(request, now, cancellationToken);

        // T6: mỗi máy một phiên; người khác đăng nhập thì phiên cũ kết thúc, đơn trên máy vẫn giữ
        await sessions.EndOpenOnDeviceAsync(device.Id, now, cancellationToken);

        var sessionToken = sessionTokens.Create();
        var session = UserSession.Start(user.Id, device.Id, sessionToken.Hash, now);
        sessions.Add(session);

        // Lưu để có id phiên cho người đăng nhập
        await unitOfWork.SaveChangesAsync(cancellationToken);
        UserAudit.LogLogin(auditLogger, user, device);
        return new LoginResult(sessionToken.Token, new SignedInUser(user.Id, session.Id, user.FirstName, user.FullName, user.Role));
    }

    private async Task<Device> RegisterDeviceAsync(LoginRequest request, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var codes = await codeGenerator.IssueAsync([Device.CodePrefix], cancellationToken);
        var device = Device.Register(codes[0], request.InstallationId, request.DeviceName, now);
        devices.Add(device);

        // Lưu để có id thiết bị cho phiên
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return device;
    }

    private enum LoginOutcome
    {
        SignedIn,
        WrongCredentials,

        // Tên không có thật: đếm lần sai trong bộ nhớ sau transaction (T23)
        UnknownUsername,
        TemporarilyLocked,
        LockedByOwner,
    }

    private sealed record LoginAttempt(LoginOutcome Outcome, LoginResult? Result)
    {
        public static LoginAttempt SignedIn(LoginResult result) => new(LoginOutcome.SignedIn, result);

        public static LoginAttempt Failed(LoginOutcome outcome) => new(outcome, null);
    }
}
