using AppManagers.Infrastructure.Security;
using AppManagers.Shared.Auth.Application;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using AppManagers.Shared.Auth.Domain;

namespace AppManagers.UnitTests.Security;

public sealed class PasswordHasherTests
{
    private readonly IPasswordHasher _hasher = new ServiceCollection()
        .AddAppManagersSecurity()
        .BuildServiceProvider()
        .GetRequiredService<IPasswordHasher>();

    [Fact]
    public void HashDoesNotContainThePassword()
    {
        var hash = _hasher.Hash("mat-khau-chu-tiem");

        Assert.DoesNotContain("mat-khau-chu-tiem", hash, StringComparison.Ordinal);
    }

    // Muối ngẫu nhiên: hai người cùng mật khẩu không có cùng mã băm
    [Fact]
    public void SamePasswordGivesDifferentHashes()
    {
        Assert.NotEqual(_hasher.Hash("mat-khau-chu-tiem"), _hasher.Hash("mat-khau-chu-tiem"));
    }

    // Bước 6 kiểm tra đăng nhập bằng cùng thuật toán của ASP.NET
    [Fact]
    public void HashVerifiesWithAspNetPasswordHasher()
    {
        var hash = _hasher.Hash("mat-khau-chu-tiem");

        var result = new PasswordHasher<User>().VerifyHashedPassword(null!, hash, "mat-khau-chu-tiem");

        Assert.Equal(PasswordVerificationResult.Success, result);
    }
}
