namespace Ballast.Domain.Entities.Pipeline;

/// <summary>Values for <see cref="PipelineVersionFile.FileType"/> (§5).</summary>
public static class ArtifactFileTypeNames
{
    public const string Input = "input";
    public const string PocWeb = "poc-web";
    public const string PocMobile = "poc-mobile";
    public const string Documentation = "documentation";
}
