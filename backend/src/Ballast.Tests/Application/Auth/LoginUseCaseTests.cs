using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Moq;
using Ballast.Application.Interfaces.Auth;
using Ballast.Application.Services.Auth;
using Ballast.Application.Services.Jwt.Interfaces;
using Ballast.Application.Services.Jwt.Models;
using Ballast.Application.UserCases.Auth.Login;
using Ballast.CrossCutting.Validation;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Tests.Application.Auth;

public class LoginUseCaseTests
{
    private static Mock<UserManager<ApplicationUser>> MockUserManager()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        return new Mock<UserManager<ApplicationUser>>(store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
    }

    private static Mock<SignInManager<ApplicationUser>> MockSignInManager(UserManager<ApplicationUser> um)
    {
        var accessor = new Mock<IHttpContextAccessor>();
        var claimsFactory = new Mock<IUserClaimsPrincipalFactory<ApplicationUser>>();
        return new Mock<SignInManager<ApplicationUser>>(um, accessor.Object, claimsFactory.Object, null!, null!, null!, null!);
    }

    private sealed class Harness
    {
        public Mock<UserManager<ApplicationUser>> UserManager { get; } = MockUserManager();
        public Mock<SignInManager<ApplicationUser>> SignInManager { get; }
        public ValidationErrorCollector Errors { get; } = new();
        public Mock<IJwtTokenService> Jwt { get; } = new();
        public Mock<ILoginResponseBuilder> Builder { get; } = new();
        public Mock<ILoginAlertNotificationService> Alert { get; } = new();
        public Mock<IAuthMetrics> Metrics { get; } = new();
        public LoginUseCase UseCase { get; }

        public Harness()
        {
            SignInManager = MockSignInManager(UserManager.Object);
            var validator = new Mock<IValidator<LoginRequest>>();
            validator.Setup(v => v.Validate(It.IsAny<LoginRequest>())).Returns(ValidationResult.Ok());
            Jwt.Setup(j => j.GenerateToken(It.IsAny<ApplicationUser>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()))
                .Returns(new TokenResult { AccessToken = "acc", RefreshToken = "ref", AccessTokenExpiresAtUtc = DateTime.UtcNow.AddMinutes(10), RefreshTokenExpiresAtUtc = DateTime.UtcNow.AddDays(7) });
            Builder.Setup(b => b.BuildAndPersistAsync(It.IsAny<ApplicationUser>(), It.IsAny<TokenResult>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ApplicationUser u, TokenResult t, string? _, string? _, bool _, Guid? _, CancellationToken _) =>
                    new LoginResponse(t.AccessToken, t.RefreshToken, "Bearer", t.AccessTokenExpiresAtUtc, t.RefreshTokenExpiresAtUtc, u.Id, u.Email ?? "", Guid.NewGuid()));
            UseCase = new LoginUseCase(UserManager.Object, SignInManager.Object, validator.Object, Errors, Jwt.Object, Builder.Object, Alert.Object, Metrics.Object);
        }
    }

    private static ApplicationUser ConfirmedUser() => new()
    {
        Id = Guid.NewGuid(),
        Email = "a@b.com",
        UserName = "alice",
        EmailConfirmed = true
    };

    [Fact]
    public async Task Login_Succeeds_For_Valid_Confirmed_User()
    {
        var h = new Harness();
        var user = ConfirmedUser();
        h.UserManager.Setup(m => m.FindByEmailAsync("a@b.com")).ReturnsAsync(user);
        h.SignInManager.Setup(s => s.PasswordSignInAsync(user, "pw", false, true)).ReturnsAsync(SignInResult.Success);
        h.UserManager.Setup(m => m.GetRolesAsync(user)).ReturnsAsync(new List<string> { "Client" });

        var result = await h.UseCase.ExecuteAsync(new LoginRequest { Email = "a@b.com", Password = "pw" });

        Assert.NotNull(result);
        Assert.Equal("acc", result!.AccessToken);
        Assert.False(h.Errors.HasErrors);
    }

    [Fact]
    public async Task Login_Fails_For_Wrong_Password()
    {
        var h = new Harness();
        var user = ConfirmedUser();
        h.UserManager.Setup(m => m.FindByEmailAsync("a@b.com")).ReturnsAsync(user);
        h.SignInManager.Setup(s => s.PasswordSignInAsync(user, "pw", false, true)).ReturnsAsync(SignInResult.Failed);

        var result = await h.UseCase.ExecuteAsync(new LoginRequest { Email = "a@b.com", Password = "pw" });

        Assert.Null(result);
        Assert.True(h.Errors.HasErrors);
    }

    [Fact]
    public async Task Login_Fails_When_Email_Not_Confirmed()
    {
        var h = new Harness();
        var user = ConfirmedUser();
        user.EmailConfirmed = false;
        h.UserManager.Setup(m => m.FindByEmailAsync("a@b.com")).ReturnsAsync(user);
        h.SignInManager.Setup(s => s.PasswordSignInAsync(user, "pw", false, true)).ReturnsAsync(SignInResult.Success);

        var result = await h.UseCase.ExecuteAsync(new LoginRequest { Email = "a@b.com", Password = "pw" });

        Assert.Null(result);
        Assert.True(h.Errors.HasErrors);
    }

    [Fact]
    public async Task Login_Fails_When_Admin_Suspended()
    {
        var h = new Harness();
        var user = ConfirmedUser();
        user.AdminSuspendedAtUtc = DateTime.UtcNow;
        h.UserManager.Setup(m => m.FindByEmailAsync("a@b.com")).ReturnsAsync(user);

        var result = await h.UseCase.ExecuteAsync(new LoginRequest { Email = "a@b.com", Password = "pw" });

        Assert.Null(result);
        Assert.True(h.Errors.HasErrors);
    }
}
