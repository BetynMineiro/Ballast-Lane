using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Adapters.PostgresSQL.Identity;

/// <summary>
/// Authentication DbContext: the ASP.NET Core Identity tables plus the auth token entities
/// (refresh tokens, password reset codes, email confirmation tokens). Lives in the
/// <c>identity</c> schema of the Ballast database, alongside — but independent of —
/// <see cref="App.BallastAppDbContext"/>. Runs on PostgreSQL (Npgsql + EF Core migrations) in
/// normal operation; the EF Core InMemory provider is used only for E2E tests.
/// </summary>
public class BallastIdentityDbContext(DbContextOptions<BallastIdentityDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options)
{
    public const string SchemaName = "identity";

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PasswordResetCode> PasswordResetCodes => Set<PasswordResetCode>();
    public DbSet<EmailConfirmationToken> EmailConfirmationTokens => Set<EmailConfirmationToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema(SchemaName);
        base.OnModelCreating(builder);

        builder.Entity<RefreshToken>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.TokenHash).HasMaxLength(64);
            e.Property(x => x.DeviceId).HasMaxLength(256);
            e.Property(x => x.DeviceName).HasMaxLength(256);
            e.Property(x => x.RememberMe).HasDefaultValue(true);
            e.HasIndex(x => new { x.UserId, x.Consumed });
            e.HasIndex(x => new { x.TokenHash, x.Consumed });
            e.HasIndex(x => x.ExpiresAtUtc);
            e.HasOne(x => x.Parent)
                .WithMany()
                .HasForeignKey(x => x.ParentTokenId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.ParentTokenId);
        });

        builder.Entity<PasswordResetCode>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.CodeHash).HasMaxLength(64);
            e.HasIndex(x => new { x.UserId, x.CodeHash });
            e.HasIndex(x => x.ExpiresAtUtc);
        });

        builder.Entity<EmailConfirmationToken>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.TokenHash).HasMaxLength(64);
            e.HasIndex(x => x.TokenHash);
            e.HasIndex(x => x.ExpiresAtUtc);
        });
    }
}
