namespace AppManagers.Shared.Auth.Application;

/// <param name="SessionToken">Mã phiên gốc, chỉ để đặt vào cookie.</param>
public sealed record LoginResult(string SessionToken, SignedInUser User);
