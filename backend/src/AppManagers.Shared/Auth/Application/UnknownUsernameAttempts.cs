using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Shared.Auth.Application;

/// <summary>
/// Đếm lần sai cho tên đăng nhập không có thật, giữ trong bộ nhớ (T23): sau 5 lần cũng báo khoá tạm như tên có thật,
/// để câu "Đã nhập sai 5 lần" không cho người lạ biết tên nào có thật. App chỉ chạy một bản nên bộ nhớ là đủ;
/// khởi động lại thì đếm lại, chỉ làm người dò được thử thêm vài lần.
/// </summary>
public sealed class UnknownUsernameAttempts(TimeProvider timeProvider)
{
    // Giới hạn số tên giữ lại để người dò tên ngẫu nhiên không làm đầy bộ nhớ; giới hạn theo máy (T21) đã làm việc dò rất chậm
    private const int MaxTrackedUsernames = 10_000;

    private readonly Lock _lock = new();
    private readonly Dictionary<string, FailedLogins> _failedLoginsByUsername = new(StringComparer.Ordinal);

    public bool IsLocked(string normalizedUsername)
    {
        lock (_lock)
        {
            return _failedLoginsByUsername.TryGetValue(normalizedUsername, out var failedLogins)
                && failedLogins.IsLocked(timeProvider.GetUtcNow());
        }
    }

    /// <summary>Ghi một lần sai; trả về true khi lần này làm tên đó bị khoá tạm.</summary>
    public bool RecordFailure(string normalizedUsername)
    {
        var now = timeProvider.GetUtcNow();
        lock (_lock)
        {
            if (!_failedLoginsByUsername.ContainsKey(normalizedUsername) && _failedLoginsByUsername.Count >= MaxTrackedUsernames)
            {
                RemoveUnlockedEntries(now);
            }

            var current = _failedLoginsByUsername.GetValueOrDefault(normalizedUsername, FailedLogins.None);
            var next = current.AfterFailure(now);
            _failedLoginsByUsername[normalizedUsername] = next;
            return next.IsLocked(now);
        }
    }

    // Bỏ các tên chưa bị khoá hoặc đã hết khoá; tên đang khoá giữ lại để câu báo vẫn đúng
    private void RemoveUnlockedEntries(DateTimeOffset now)
    {
        foreach (var (username, failedLogins) in _failedLoginsByUsername.ToList())
        {
            if (!failedLogins.IsLocked(now))
            {
                _failedLoginsByUsername.Remove(username);
            }
        }
    }
}
