using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Ballast.Adapters.PostgresSQL.App;
using Ballast.Adapters.PostgresSQL.Identity;
using Ballast.Application.Interfaces.Auth;
using Ballast.CrossCutting.Configurations;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Api;

internal static class BallastProgramSetup
{
    /// <summary>JWT Bearer authentication + authorization (AdminOnly policy). Revokes tokens for deleted/suspended users.</summary>
    internal static void AddJwtAndAuthorization(WebApplicationBuilder builder)
    {
        var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        builder.Services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            // SignInManager.PasswordSignInAsync signs into this scheme; the app itself authenticates via JWT.
            options.DefaultSignInScheme = IdentityConstants.ApplicationScheme;
        })
            .AddCookie(IdentityConstants.ApplicationScheme, _ => { })
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                var validationKeys = JwtSigningKeyBuilder.CreateValidationKeys(jwtOptions);
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidAudience = jwtOptions.Audience,
                    IssuerSigningKeys = validationKeys,
                    RoleClaimType = "roles"
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = OnJwtTokenValidatedAsync,
                };
            });
        builder.Services.AddMemoryCache();
        builder.Services.AddAuthorizationBuilder()
            .AddPolicy("AdminOnly", policy => policy.RequireRole(RoleNames.Admin));
    }

    /// <summary>After JWT validation, fail closed if the user was deleted or admin-suspended since the token was issued.</summary>
    private static async Task OnJwtTokenValidatedAsync(TokenValidatedContext ctx)
    {
        var sub = ctx.Principal?.FindFirstValue("sub") ?? ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(sub, out var userId))
        {
            ctx.Fail("Invalid subject claim.");
            return;
        }

        var check = ctx.HttpContext.RequestServices.GetService<IUserRevocationCheck>();
        if (check is null)
            return;

        var isValid = await check.IsValidAsync(userId, ctx.HttpContext.RequestAborted).ConfigureAwait(false);
        if (!isValid)
            ctx.Fail("User is no longer active.");
    }

    /// <summary>Applies pending EF Core migrations (PostgreSQL only) to both contexts, then runs the identity seed (all idempotent).</summary>
    internal static async Task RunSeedOnStartupAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();

        // On a real relational provider (PostgreSQL) auto-apply migrations so the schema exists before seeding.
        // On the E2E InMemory provider Migrate() throws, so skip it — InMemory materializes the model directly.
        // Identity first for determinism; the two contexts have no dependency on each other.
        var identityDb = scope.ServiceProvider.GetRequiredService<BallastIdentityDbContext>();
        if (identityDb.Database.IsRelational())
            await identityDb.Database.MigrateAsync();

        var appDb = scope.ServiceProvider.GetRequiredService<BallastAppDbContext>();
        if (appDb.Database.IsRelational())
            await appDb.Database.MigrateAsync();

        await IdentitySeed.SeedAsync(scope.ServiceProvider);
    }

    internal static void AddRateLimiterPolicies(WebApplicationBuilder builder)
    {
        var rateLimitApi = builder.Configuration.GetSection("RateLimit:Api").Get<RateLimitOptions>() ?? new RateLimitOptions { PermitLimit = 100, WindowSeconds = 60 };
        var rateLimitAuth = builder.Configuration.GetSection("RateLimit:Auth").Get<RateLimitOptions>() ?? new RateLimitOptions { PermitLimit = 30, WindowSeconds = 60 };
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("api", context => PartitionByIp(context, rateLimitApi));
            options.AddPolicy("auth", context => PartitionByIp(context, rateLimitAuth));
        });
    }

    private static RateLimitPartition<string> PartitionByIp(HttpContext context, RateLimitOptions options)
    {
        var key = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = options.PermitLimit,
            Window = TimeSpan.FromSeconds(options.WindowSeconds),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0
        });
    }

    internal static void AddCorsPolicy(WebApplicationBuilder builder)
    {
        var corsOptions = builder.Configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>() ?? new CorsOptions();
        var allowedOrigins = corsOptions.AllowedOrigins
            .Where(o => !string.IsNullOrWhiteSpace(o))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var portFrom = corsOptions.LocalhostPortFrom;
        var portTo = corsOptions.LocalhostPortTo;
        var hasRange = portFrom.HasValue && portTo.HasValue;

        bool IsOriginAllowed(string origin)
        {
            if (allowedOrigins.Contains(origin)) return true;
            if (!hasRange) return false;
            if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri)) return false;
            var isLocalhost = uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                           || uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase);
            return isLocalhost && uri.Port >= portFrom!.Value && uri.Port <= portTo!.Value;
        }

        builder.Services.AddCors(options =>
        {
            options.AddPolicy("DefaultCors", corsPolicyBuilder =>
            {
                if (allowedOrigins.Count > 0 || hasRange)
                    corsPolicyBuilder.SetIsOriginAllowed(IsOriginAllowed).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
                else
                    corsPolicyBuilder.SetIsOriginAllowed(_ => false).AllowAnyHeader().AllowAnyMethod();
            });
        });
    }
}
