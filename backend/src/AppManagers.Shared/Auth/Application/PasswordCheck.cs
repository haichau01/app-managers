namespace AppManagers.Shared.Auth.Application;

public enum PasswordCheck
{
    Wrong,
    Correct,

    /// <summary>Đúng, nhưng mã băm dùng cách băm cũ hoặc ít vòng hơn hiện tại: nên băm lại.</summary>
    CorrectButHashOutdated,
}
