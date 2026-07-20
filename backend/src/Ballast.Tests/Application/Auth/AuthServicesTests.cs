using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Moq;
using Ballast.Application.CurrentUserContext;
using Ballast.Application.Services.Auth;
using Ballast.Application.Services.Jwt;
using Ballast.CrossCutting.Configurations;
using Ballast.CrossCutting.Security;
using Ballast.Domain.Entities.Identity;
using System.Security.Claims;

namespace Ballast.Tests.Application.Auth;

public class AuthServicesTests
{
    private static JwtOptions JwtOpts() => new()
    {
        SecretKey = "Ballast-Unit-Test-Jwt-SecretKey-Minimum-32-Characters",
        Issuer = "ballast",
        Audience = "ballast",
        ExpirationMinutes = 10
    };

    [Fact]
    public void JwtTokenService_Embeds_Sub_Email_And_Roles()
    {
        var svc = new JwtTokenService(Options.Create(JwtOpts()));
        var user = new ApplicationUser { Id = Guid.NewGuid(), Email = "a@b.com", UserName = "alice" };
        var result = svc.GenerateToken(user, ["Admin"]);

        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(result.RefreshToken));

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.AccessToken);
        Assert.Equal(user.Id.ToString(), jwt.Claims.First(c => c.Type == "sub").Value);
        Assert.Equal("a@b.com", jwt.Claims.First(c => c.Type == "email").Value);
        Assert.Contains(jwt.Claims, c => c.Type == "roles" && c.Value == "Admin");
        // Provider / avatar claims are intentionally not emitted.
        Assert.DoesNotContain(jwt.Claims, c => c.Type == "avatar_url");
        Assert.DoesNotContain(jwt.Claims, c => c.Type == "provider_id");
    }

    [Fact]
    public void ConfirmationCodeGenerator_Produces_8_Char_Codes()
    {
        var code = ConfirmationCodeGenerator.Generate();
        Assert.Equal(8, code.Length);
        Assert.All(code, ch => Assert.Contains(ch, "ABCDEFGHJKMNPQRTUVWXYZ23467"));
    }

    [Fact]
    public void TokenHasher_Is_Deterministic_And_TrimInsensitive()
    {
        Assert.Equal(TokenHasher.Hash("abc"), TokenHasher.Hash("  abc  "));
        Assert.NotEqual(TokenHasher.Hash("abc"), TokenHasher.Hash("abd"));
    }

    [Fact]
    public void LoginReportLinkTokenService_RoundTrips_When_Configured()
    {
        var opts = Options.Create(new LoginNotificationOptions { TokenSigningKey = new string('k', 40) });
        var svc = new LoginReportLinkTokenService(opts);
        Assert.True(svc.IsConfigured);

        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var token = svc.CreateToken(userId, sessionId);
        Assert.True(svc.TryValidate(token, out var u, out var s));
        Assert.Equal(userId, u);
        Assert.Equal(sessionId, s);
        Assert.False(svc.TryValidate("garbage.token", out _, out _));
    }

    [Fact]
    public void LoginReportLinkTokenService_NotConfigured_With_Short_Key()
    {
        var svc = new LoginReportLinkTokenService(Options.Create(new LoginNotificationOptions { TokenSigningKey = "short" }));
        Assert.False(svc.IsConfigured);
    }

    [Fact]
    public void CurrentUserContext_Reads_Sub_And_Roles_From_Principal()
    {
        var userId = Guid.NewGuid();
        var identity = new ClaimsIdentity(
            [new Claim("sub", userId.ToString()), new Claim("roles", "Admin")],
            authenticationType: "test");
        var ctx = new CurrentUserContext(AccessorFor(new ClaimsPrincipal(identity)));

        Assert.Equal(userId, ctx.UserId);
        Assert.True(ctx.IsAdmin);
        Assert.Equal("Admin", ctx.Role);
    }

    [Fact]
    public void CurrentUserContext_Is_Null_When_Unauthenticated()
    {
        var ctx = new CurrentUserContext(AccessorFor(new ClaimsPrincipal(new ClaimsIdentity())));
        Assert.Null(ctx.UserId);
        Assert.False(ctx.IsAdmin);
    }

    private static IHttpContextAccessor AccessorFor(ClaimsPrincipal principal)
    {
        var httpContext = new Mock<HttpContext>();
        httpContext.SetupGet(c => c.User).Returns(principal);
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.SetupGet(a => a.HttpContext).Returns(httpContext.Object);
        return accessor.Object;
    }
}
