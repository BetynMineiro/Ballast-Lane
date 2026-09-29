using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ballast.Adapters.PostgresSQL.App.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "app");

            migrationBuilder.CreateTable(
                name: "ArtifactVersions",
                schema: "app",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PipelineProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    ParentVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ChangeSummary = table.Column<string>(type: "character varying(4096)", maxLength: 4096, nullable: true),
                    PipelineStatus = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CurrentStepIndex = table.Column<int>(type: "integer", nullable: false),
                    PipelineError = table.Column<string>(type: "character varying(4096)", maxLength: 4096, nullable: true),
                    PipelineStartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PipelineCompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ArtifactVersions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PipelineArtifacts",
                schema: "app",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ContentJson = table.Column<string>(type: "text", nullable: false),
                    CreatedByAgent = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PipelineArtifacts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PipelineFinalArtifacts",
                schema: "app",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PipelineProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    OriginalFileName = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    StorageObjectPath = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PipelineFinalArtifacts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PipelineHtmlPocs",
                schema: "app",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PipelineProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    PocKind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    OriginalFileName = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    StorageObjectPath = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PipelineHtmlPocs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PipelineInputDocuments",
                schema: "app",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PipelineProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    OriginalFileName = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    StorageObjectPath = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PipelineInputDocuments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PipelineProjects",
                schema: "app",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Description = table.Column<string>(type: "character varying(4096)", maxLength: 4096, nullable: true),
                    ExpectedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    DeletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PipelineProjects", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PipelineVersionFiles",
                schema: "app",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    StorageObjectPath = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                    OriginalFileName = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PipelineVersionFiles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StoredFiles",
                schema: "app",
                columns: table => new
                {
                    ObjectPath = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                    Content = table.Column<byte[]>(type: "bytea", nullable: false),
                    ContentType = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoredFiles", x => x.ObjectPath);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ArtifactVersions_ParentVersionId",
                schema: "app",
                table: "ArtifactVersions",
                column: "ParentVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_ArtifactVersions_PipelineProjectId_VersionNumber",
                schema: "app",
                table: "ArtifactVersions",
                columns: new[] { "PipelineProjectId", "VersionNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_PipelineArtifacts_VersionId_ArtifactType",
                schema: "app",
                table: "PipelineArtifacts",
                columns: new[] { "VersionId", "ArtifactType" });

            migrationBuilder.CreateIndex(
                name: "IX_PipelineFinalArtifacts_PipelineProjectId",
                schema: "app",
                table: "PipelineFinalArtifacts",
                column: "PipelineProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_PipelineHtmlPocs_PipelineProjectId",
                schema: "app",
                table: "PipelineHtmlPocs",
                column: "PipelineProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_PipelineInputDocuments_PipelineProjectId",
                schema: "app",
                table: "PipelineInputDocuments",
                column: "PipelineProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_PipelineProjects_CreatedAtUtc",
                schema: "app",
                table: "PipelineProjects",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_PipelineProjects_DeletedAtUtc",
                schema: "app",
                table: "PipelineProjects",
                column: "DeletedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_PipelineVersionFiles_VersionId",
                schema: "app",
                table: "PipelineVersionFiles",
                column: "VersionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ArtifactVersions",
                schema: "app");

            migrationBuilder.DropTable(
                name: "PipelineArtifacts",
                schema: "app");

            migrationBuilder.DropTable(
                name: "PipelineFinalArtifacts",
                schema: "app");

            migrationBuilder.DropTable(
                name: "PipelineHtmlPocs",
                schema: "app");

            migrationBuilder.DropTable(
                name: "PipelineInputDocuments",
                schema: "app");

            migrationBuilder.DropTable(
                name: "PipelineProjects",
                schema: "app");

            migrationBuilder.DropTable(
                name: "PipelineVersionFiles",
                schema: "app");

            migrationBuilder.DropTable(
                name: "StoredFiles",
                schema: "app");
        }
    }
}
