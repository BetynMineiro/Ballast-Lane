using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ballast.Application.CurrentUserContext;
using CurrentUserContextImpl = Ballast.Application.CurrentUserContext.CurrentUserContext;
using Ballast.Application.Interfaces.Auth;
using Ballast.Application.Metrics;
using Ballast.Application.Services.Auth;
using Ballast.Application.Services.EntityId;
using Ballast.Application.Services.Jwt;
using Ballast.Application.Services.Jwt.Interfaces;
using Ballast.Application.UserCases.Auth.ConfirmEmail;
using Ballast.Application.UserCases.Auth.ForgotPassword;
using Ballast.Application.UserCases.Auth.Login;
using Ballast.Application.UserCases.Auth.Logout;
using Ballast.Application.UserCases.Auth.Refresh;
using Ballast.Application.UserCases.Auth.Register;
using Ballast.Application.UserCases.Auth.ResendConfirmation;
using Ballast.Application.UserCases.Auth.ResetPassword;
using Ballast.Application.UserCases.Auth.Sessions;
using Ballast.Application.UserCases.Auth.Validators;
using Ballast.Application.UserCases.Roles;
using Ballast.Application.UserCases.Users;
using Ballast.Application.UserCases.Users.AdminSendPasswordReset;
using Ballast.Application.UserCases.Users.ChangePassword;
using Ballast.Application.UserCases.Users.CreateUser;
using Ballast.Application.UserCases.Users.GetUser;
using Ballast.Application.UserCases.Users.Lifecycle;
using Ballast.Application.UserCases.Users.ListUsers;
using Ballast.Application.UserCases.Users.UpdateUser;
using Ballast.Application.UserCases.Users.Validators;
using Ballast.CrossCutting.Configurations;
using Ballast.CrossCutting.Validation;

namespace Ballast.Application;

/// <summary>DI for the ported authentication mechanism (auth/users/roles use cases, JWT/auth/session services).</summary>
public static class AuthApplicationModule
{
    public static IServiceCollection AddAuthApplication(this IServiceCollection services, IConfiguration configuration)
    {
        // Options
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<LoginNotificationOptions>(configuration.GetSection(LoginNotificationOptions.SectionName));

        // Shared infra
        services.TryAddSingleton<IEntityIdGenerator, EntityIdGenerator>();
        services.TryAddScoped<IValidationErrorCollector, ValidationErrorCollector>();
        services.AddScoped<ICurrentUserContext, CurrentUserContextImpl>();

        // Auth services
        services.AddSingleton<IAuthMetrics, AuthMetrics>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddScoped<ILoginResponseBuilder, LoginResponseBuilder>();
        services.AddSingleton<ILoginReportLinkTokenService, LoginReportLinkTokenService>();
        services.AddScoped<ILoginAlertNotificationService, LoginAlertNotificationService>();
        services.AddScoped<ISecurityAlertNotifier, SecurityAlertNotifier>();
        services.AddScoped<IDefaultRoleNameProvider, DefaultRoleNameProvider>();

        // Auth use cases
        services.AddScoped<ILoginUseCase, LoginUseCase>();
        services.AddScoped<IRegisterUseCase, RegisterUseCase>();
        services.AddScoped<IRefreshTokenUseCase, RefreshTokenUseCase>();
        services.AddScoped<IForgotPasswordUseCase, ForgotPasswordUseCase>();
        services.AddScoped<IResetPasswordUseCase, ResetPasswordUseCase>();
        services.AddScoped<IConfirmEmailUseCase, ConfirmEmailUseCase>();
        services.AddScoped<IResendConfirmationUseCase, ResendConfirmationUseCase>();
        services.AddScoped<ILogoutUseCase, LogoutUseCase>();
        services.AddScoped<IReportUnauthorizedSessionFromLinkUseCase, ReportUnauthorizedSessionFromLinkUseCase>();

        // Users use cases
        services.AddScoped<IListUsersUseCase, ListUsersUseCase>();
        services.AddScoped<IGetUserUseCase, GetUserUseCase>();
        services.AddScoped<ICreateUserUseCase, CreateUserUseCase>();
        services.AddScoped<IUpdateUserUseCase, UpdateUserUseCase>();
        services.AddScoped<IChangePasswordUseCase, ChangePasswordUseCase>();
        services.AddScoped<IDeleteUserUseCase, DeleteUserUseCase>();
        services.AddScoped<IRestoreUserUseCase, RestoreUserUseCase>();
        services.AddScoped<ISuspendUserUseCase, SuspendUserUseCase>();
        services.AddScoped<IResumeSuspendedUserUseCase, ResumeSuspendedUserUseCase>();
        services.AddScoped<IUnlockUserUseCase, UnlockUserUseCase>();
        services.AddScoped<IAdminSendPasswordResetUseCase, AdminSendPasswordResetUseCase>();

        // Roles use cases
        services.AddScoped<IGetRoleUseCase, GetRoleUseCase>();
        services.AddScoped<IGetRolesListUseCase, GetRolesListUseCase>();

        // Validators
        services.AddScoped<IValidator<LoginRequest>, LoginRequestValidator>();
        services.AddScoped<IValidator<RegisterRequest>, RegisterRequestValidator>();
        services.AddScoped<IValidator<RefreshTokenRequest>, RefreshTokenRequestValidator>();
        services.AddScoped<IValidator<ForgotPasswordRequest>, ForgotPasswordRequestValidator>();
        services.AddScoped<IValidator<ResetPasswordRequest>, ResetPasswordRequestValidator>();
        services.AddScoped<IValidator<ConfirmEmailRequest>, ConfirmEmailRequestValidator>();
        services.AddScoped<IValidator<CreateUserRequest>, CreateUserRequestValidator>();
        services.AddScoped<IValidator<UpdateUserRequest>, UpdateUserRequestValidator>();
        services.AddScoped<IValidator<ChangePasswordRequest>, ChangePasswordRequestValidator>();

        return services;
    }
}
