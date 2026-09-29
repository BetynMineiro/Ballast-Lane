using Microsoft.EntityFrameworkCore;
using Ballast.Adapters.PostgresSQL.App.Storage;
using Ballast.Domain.Entities.Pipeline;

namespace Ballast.Adapters.PostgresSQL.App;

/// <summary>
/// Application-domain DbContext: pipeline projects, artifact versions, per-step artifacts,
/// version files, input documents, final artifacts, HTML PoCs, and the file bytes in
/// <see cref="StoredFile"/>. Lives in the <c>app</c> schema of the Ballast database.
/// </summary>
/// <remarks>
/// INVARIANT: no entity in this context may hold a foreign key or navigation property to an
/// Identity entity. User references (<c>CreatedByUserId</c>, <c>UpdatedByUserId</c>) stay plain
/// <c>Guid?</c> with no navigation, resolved in the application layer. That absence of a
/// cross-context FK is what lets the two contexts stay independent; breaking it breaks the
/// separation. Enforced by <c>Ballast.Tests/Adapters/PostgresSQL/DbContextSeparationTests.cs</c>.
/// </remarks>
public class BallastAppDbContext(DbContextOptions<BallastAppDbContext> options) : DbContext(options)
{
    public const string SchemaName = "app";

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
        builder.HasDefaultSchema(SchemaName);
        base.OnModelCreating(builder);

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
