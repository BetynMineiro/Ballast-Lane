using Ballast.Application.UserCases.Auth.ConfirmEmail;
using Ballast.Application.UserCases.Auth.ForgotPassword;
using Ballast.Application.UserCases.Auth.Login;
using Ballast.Application.UserCases.Auth.Refresh;
using Ballast.Application.UserCases.Auth.Register;
using Ballast.Application.UserCases.Auth.ResetPassword;
using Ballast.Application.UserCases.Users.Validators;
using Ballast.CrossCutting.Validation;

namespace Ballast.Application.UserCases.Auth.Validators;

public class LoginRequestValidator : IValidator<LoginRequest>
{
    public ValidationResult Validate(LoginRequest? value)
    {
        var errors = new List<string>();
        if (value == null)
        {
            errors.Add("Login request is required.");
            return ValidationResult.Fail(errors);
        }

        if (string.IsNullOrWhiteSpace(value.Email))
            errors.Add("Email is required.");
        else if (!value.Email.Contains('@') || value.Email.Length < 5)
            errors.Add("Email must be a valid email address.");

        if (string.IsNullOrWhiteSpace(value.Password))
            errors.Add("Password is required.");

        return errors.Count == 0 ? ValidationResult.Ok() : ValidationResult.Fail(errors);
    }
}

public class RegisterRequestValidator : IValidator<RegisterRequest>
{
    public ValidationResult Validate(RegisterRequest? value)
    {
        var errors = new List<string>();
        if (value == null)
        {
            errors.Add("Register request is required.");
            return ValidationResult.Fail(errors);
        }

        if (string.IsNullOrWhiteSpace(value.Email))
            errors.Add("Email is required.");
        else if (!value.Email.Contains('@') || value.Email.Length < 5)
            errors.Add("Email must be a valid email address.");

        if (string.IsNullOrWhiteSpace(value.UserName))
            errors.Add("User name is required.");
        else if (value.UserName.Trim().Length > 256)
            errors.Add("User name must be at most 256 characters.");

        if (string.IsNullOrWhiteSpace(value.Password))
            errors.Add("Password is required.");
        else
            CreateUserRequestValidator.AddPasswordErrors(value.Password, errors);

        if (PhoneNumberValidation.GetErrorMessage(value.PhoneNumber) is { } phoneError)
            errors.Add(phoneError);

        return errors.Count == 0 ? ValidationResult.Ok() : ValidationResult.Fail(errors);
    }
}

public class RefreshTokenRequestValidator : IValidator<RefreshTokenRequest>
{
    public ValidationResult Validate(RefreshTokenRequest? value)
    {
        if (value == null || string.IsNullOrWhiteSpace(value.RefreshToken))
            return ValidationResult.Fail(new List<string> { "Refresh token is required." });
        return ValidationResult.Ok();
    }
}

public class ForgotPasswordRequestValidator : IValidator<ForgotPasswordRequest>
{
    public ValidationResult Validate(ForgotPasswordRequest? value)
    {
        if (value == null || string.IsNullOrWhiteSpace(value.Email))
            return ValidationResult.Fail(new List<string> { "Email is required." });
        if (!value.Email.Contains('@') || value.Email.Trim().Length < 5)
            return ValidationResult.Fail(new List<string> { "A valid email is required." });
        return ValidationResult.Ok();
    }
}

public class ResetPasswordRequestValidator : IValidator<ResetPasswordRequest>
{
    public ValidationResult Validate(ResetPasswordRequest? value)
    {
        var errors = new List<string>();
        if (value == null)
        {
            errors.Add("Reset password request is required.");
            return ValidationResult.Fail(errors);
        }
        if (string.IsNullOrWhiteSpace(value.Email))
            errors.Add("Email is required.");
        else if (!value.Email.Contains('@') || value.Email.Trim().Length < 5)
            errors.Add("A valid email is required.");
        if (string.IsNullOrWhiteSpace(value.Code))
            errors.Add("Code is required.");
        if (string.IsNullOrWhiteSpace(value.NewPassword))
            errors.Add("New password is required.");
        else
            CreateUserRequestValidator.AddPasswordErrors(value.NewPassword, errors);
        return errors.Count == 0 ? ValidationResult.Ok() : ValidationResult.Fail(errors);
    }
}

public class ConfirmEmailRequestValidator : IValidator<ConfirmEmailRequest>
{
    public ValidationResult Validate(ConfirmEmailRequest? value)
    {
        var errors = new List<string>();
        if (value == null)
        {
            errors.Add("Confirm email request is required.");
            return ValidationResult.Fail(errors);
        }
        if (string.IsNullOrWhiteSpace(value.Email))
            errors.Add("Email is required.");
        if (string.IsNullOrWhiteSpace(value.Code))
            errors.Add("Code is required.");
        return errors.Count == 0 ? ValidationResult.Ok() : ValidationResult.Fail(errors);
    }
}
