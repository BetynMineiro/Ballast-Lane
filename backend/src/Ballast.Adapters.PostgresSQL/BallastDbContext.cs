using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Ballast.Adapters.PostgresSQL.Storage;
using Ballast.Domain.Entities.Identity;
using Ballast.Domain.Entities.Pipeline;

namespace Ballast.Adapters.PostgresSQL;

/// <summary>
/// Unified EF Core DbContext for Ballast: ASP.NET Core Identity tables, auth token entities
/// (refresh tokens, password reset codes, email confirmation tokens), and the full app/pipeline
/// domain (projects, artifact versions, artifacts, files, input documents, final artifacts,
/// HTML PoCs, and <see cref="StoredFile"/> blobs). Runs on PostgreSQL (Npgsql + EF Core
/// migrations) in normal operation; the EF Core InMemory provider is used only for E2E tests
/// (selected via <c>Testing:UseInMemoryDatabase</c>).
/// </summary>
public class BallastDbContext(DbContextOptions<BallastDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options)
{
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PasswordResetCode> PasswordResetCodes => Set<PasswordResetCode>();
    public DbSet<EmailConfirmationToken> EmailConfirmationTokens => Set<EmailConfirmationToken>();

    public DbSet<PipelineProject> PipelineProjects => Set<PipelineProject>();
    public DbSet<ArtifactVersion> ArtifactVersions => Set<ArtifactVersion>();
    public DbSet<PipelineArtifact> PipelineArtifacts => Set<PipelineArtifact>();
    public DbSet<PipelineVersionFile> PipelineVersionFiles => Set<PipelineVersionFile>();
    public DbSet<PipelineInputDocument> PipelineInputDocuments => Set<PipelineInputDocument>();
    public DbSet<PipelineFinalArtifact> PipelineFinalArtifacts => Set<PipelineFinalArtifact>();
    public DbSet<PipelineHtmlPoc> PipelineHtmlPocs => Set<PipelineHtmlPoc>();
    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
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

        builder.Entity<PipelineProject>(e =>
        {
            e.ToTable("PipelineProjects");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(256).IsRequired();
            e.Property(x => x.Description).HasMaxLength(4096);
            e.HasIndex(x => x.DeletedAtUtc);
            e.HasIndex(x => x.CreatedAtUtc);
        });

        builder.Entity<ArtifactVersion>(e =>
        {
            e.ToTable("ArtifactVersions");
            e.HasKey(x => x.Id);
            e.Property(x => x.ChangeSummary).HasMaxLength(4096);
            e.Property(x => x.PipelineError).HasMaxLength(4096);
            e.Property(x => x.PipelineStatus).HasConversion<string>().HasMaxLength(32);
            e.HasIndex(x => new { x.PipelineProjectId, x.VersionNumber });
            e.HasIndex(x => x.ParentVersionId);
        });

        builder.Entity<PipelineArtifact>(e =>
        {
            e.ToTable("PipelineArtifacts");
            e.HasKey(x => x.Id);
            e.Property(x => x.ArtifactType).HasMaxLength(128).IsRequired();
            e.Property(x => x.CreatedByAgent).HasMaxLength(128);
            // ContentJson can be large — leave as unbounded text.
            e.HasIndex(x => new { x.VersionId, x.ArtifactType });
        });

        builder.Entity<PipelineVersionFile>(e =>
        {
            e.ToTable("PipelineVersionFiles");
            e.HasKey(x => x.Id);
            e.Property(x => x.FileType).HasMaxLength(128).IsRequired();
            e.Property(x => x.StorageObjectPath).HasMaxLength(1024).IsRequired();
            e.Property(x => x.OriginalFileName).HasMaxLength(512);
            e.HasIndex(x => x.VersionId);
        });

        builder.Entity<PipelineInputDocument>(e =>
        {
            e.ToTable("PipelineInputDocuments");
            e.HasKey(x => x.Id);
            e.Property(x => x.OriginalFileName).HasMaxLength(512).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(256).IsRequired();
            e.Property(x => x.StorageObjectPath).HasMaxLength(1024).IsRequired();
            e.HasIndex(x => x.PipelineProjectId);
        });

        builder.Entity<PipelineFinalArtifact>(e =>
        {
            e.ToTable("PipelineFinalArtifacts");
            e.HasKey(x => x.Id);
            e.Property(x => x.OriginalFileName).HasMaxLength(512).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(256).IsRequired();
            e.Property(x => x.StorageObjectPath).HasMaxLength(1024).IsRequired();
            e.HasIndex(x => x.PipelineProjectId);
        });

        builder.Entity<PipelineHtmlPoc>(e =>
        {
            e.ToTable("PipelineHtmlPocs");
            e.HasKey(x => x.Id);
            e.Property(x => x.PocKind).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.OriginalFileName).HasMaxLength(512).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(256).IsRequired();
            e.Property(x => x.StorageObjectPath).HasMaxLength(1024).IsRequired();
            e.HasIndex(x => x.PipelineProjectId);
        });

        builder.Entity<StoredFile>(e =>
        {
            e.ToTable("StoredFiles");
            e.HasKey(x => x.ObjectPath);
            e.Property(x => x.ObjectPath).HasMaxLength(1024);
            e.Property(x => x.ContentType).HasMaxLength(256).IsRequired();
        });
    }
}
