namespace GitLab.Client.Models;

/// <summary>One file in the deployed Orbit skill tree.</summary>
public sealed record GitLabOrbitSkillFile
{
    public string? Path { get; init; }

    public string? Sha256 { get; init; }

    public string? Content { get; init; }
}
