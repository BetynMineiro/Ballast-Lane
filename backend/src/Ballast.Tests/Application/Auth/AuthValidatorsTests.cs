using Ballast.Application.UserCases.Auth.ForgotPassword;
using Ballast.Application.UserCases.Auth.Login;
using Ballast.Application.UserCases.Auth.Refresh;
using Ballast.Application.UserCases.Auth.Register;
using Ballast.Application.UserCases.Auth.ResetPassword;
using Ballast.Application.UserCases.Auth.Validators;
using Ballast.Application.UserCases.Users;
using Ballast.Application.UserCases.Users.Validators;

namespace Ballast.Tests.Application.Auth;

public class AuthValidatorsTests
{
    [Fact]
    public void Login_Requires_Email_And_Password()
    {
        var v = new LoginRequestValidator();
        Assert.False(v.Validate(new LoginRequest()).IsValid);
        Assert.True(v.Validate(new LoginRequest { Email = "a@b.com", Password = "x" }).IsValid);
    }

    [Theory]
    [InlineData("short1!A", true)]
    [InlineData("alllower1!", false)]  // no uppercase
    [InlineData("ALLUPPER1!", false)]  // no lowercase
    [InlineData("NoDigits!!", false)]  // no digit
    [InlineData("NoSymbol12", false)]  // no non-alphanumeric
    [InlineData("Ab1!", false)]        // too short
    public void Register_Password_Rules(string password, bool expectedValid)
    {
        var v = new RegisterRequestValidator();
        var result = v.Validate(new RegisterRequest { Email = "user@x.com", UserName = "user", Password = password });
        Assert.Equal(expectedValid, result.IsValid);
    }

    [Fact]
    public void Register_Requires_UserName()
    {
        var v = new RegisterRequestValidator();
        Assert.False(v.Validate(new RegisterRequest { Email = "user@x.com", UserName = "", Password = "Passw0rd!" }).IsValid);
    }

    [Fact]
    public void Refresh_Requires_Token()
    {
        var v = new RefreshTokenRequestValidator();
        Assert.False(v.Validate(new RefreshTokenRequest()).IsValid);
        Assert.True(v.Validate(new RefreshTokenRequest { RefreshToken = "abc" }).IsValid);
    }

    [Fact]
    public void ForgotPassword_Requires_Valid_Email()
    {
        var v = new ForgotPasswordRequestValidator();
        Assert.False(v.Validate(new ForgotPasswordRequest { Email = "nope" }).IsValid);
        Assert.True(v.Validate(new ForgotPasswordRequest { Email = "a@b.com" }).IsValid);
    }

    [Fact]
    public void ResetPassword_Requires_Email_Code_And_Strong_Password()
    {
        var v = new ResetPasswordRequestValidator();
        Assert.False(v.Validate(new ResetPasswordRequest { Email = "a@b.com", Code = "", NewPassword = "weak" }).IsValid);
        Assert.True(v.Validate(new ResetPasswordRequest { Email = "a@b.com", Code = "ABCD1234", NewPassword = "Passw0rd!" }).IsValid);
    }

    [Fact]
    public void CreateUser_Requires_Email_UserName_Password()
    {
        var v = new CreateUserRequestValidator();
        Assert.False(v.Validate(new CreateUserRequest()).IsValid);
        Assert.True(v.Validate(new CreateUserRequest { Email = "a@b.com", UserName = "user", Password = "Passw0rd!" }).IsValid);
    }

    [Fact]
    public void ChangePassword_Requires_Strong_New_Password()
    {
        var v = new ChangePasswordRequestValidator();
        Assert.False(v.Validate(new ChangePasswordRequest { NewPassword = "weak" }).IsValid);
        Assert.True(v.Validate(new ChangePasswordRequest { NewPassword = "Passw0rd!" }).IsValid);
    }
}
