using Ballast.CrossCutting.Validation;

namespace Ballast.Application.UserCases.Users.Validators;

/// <summary>Validates CreateUserRequest (email, user name, password, optional phone). Same password rules as register.</summary>
public class CreateUserRequestValidator : IValidator<CreateUserRequest>
{
    public ValidationResult Validate(CreateUserRequest? value)
    {
        var errors = new List<string>();
        if (value == null)
        {
            errors.Add("Create user request is required.");
            return ValidationResult.Fail(errors);
        }

        if (string.IsNullOrWhiteSpace(value.Email))
            errors.Add("Email is required.");
        else if (!value.Email.Contains('@') || value.Email.Length < 5)
            errors.Add("Email must be a valid email address.");

        var userName = value.UserName?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(userName))
            errors.Add("User name is required.");
        else if (userName.Length > 256)
            errors.Add("User name must be at most 256 characters.");

        if (string.IsNullOrWhiteSpace(value.Password))
            errors.Add("Password is required.");
        else
            AddPasswordErrors(value.Password, errors);

        if (value.Roles != null && value.Roles.Any(string.IsNullOrWhiteSpace))
            errors.Add("Role entries cannot be empty strings.");

        if (PhoneNumberValidation.GetErrorMessage(value.PhoneNumber) is { } phoneError)
            errors.Add(phoneError);

        return errors.Count == 0 ? ValidationResult.Ok() : ValidationResult.Fail(errors);
    }

    internal static void AddPasswordErrors(string password, List<string> errors)
    {
        if (password.Length < 8)
            errors.Add("Password must be at least 8 characters.");
        if (!password.Any(char.IsDigit))
            errors.Add("Password must contain at least one digit.");
        if (!password.Any(char.IsLower))
            errors.Add("Password must contain at least one lowercase letter.");
        if (!password.Any(char.IsUpper))
            errors.Add("Password must contain at least one uppercase letter.");
        if (password.All(char.IsLetterOrDigit))
            errors.Add("Password must contain at least one non-alphanumeric character.");
    }
}

public class UpdateUserRequestValidator : IValidator<UpdateUserRequest>
{
    public ValidationResult Validate(UpdateUserRequest? value)
    {
        if (value == null)
            return ValidationResult.Ok(); // partial update: no body is valid

        if (value.UserName != null && string.IsNullOrWhiteSpace(value.UserName))
            return ValidationResult.Fail(new List<string> { "UserName cannot be empty when provided." });

        if (PhoneNumberValidation.GetErrorMessage(value.PhoneNumber) is { } phoneError)
            return ValidationResult.Fail(new List<string> { phoneError });

        if (value.Roles != null && value.Roles.Any(string.IsNullOrWhiteSpace))
            return ValidationResult.Fail(new List<string> { "Role entries cannot be empty strings." });

        return ValidationResult.Ok();
    }
}

/// <summary>Validates ChangePasswordRequest: NewPassword required and must meet the password policy.</summary>
public class ChangePasswordRequestValidator : IValidator<ChangePasswordRequest>
{
    public ValidationResult Validate(ChangePasswordRequest? value)
    {
        var errors = new List<string>();
        if (value == null)
        {
            errors.Add("Change password request is required.");
            return ValidationResult.Fail(errors);
        }

        if (string.IsNullOrWhiteSpace(value.NewPassword))
            errors.Add("New password is required.");
        else
            CreateUserRequestValidator.AddPasswordErrors(value.NewPassword, errors);

        return errors.Count == 0 ? ValidationResult.Ok() : ValidationResult.Fail(errors);
    }
}
