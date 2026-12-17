namespace GitLab.Client.Models;

/// <summary>One skill entry in <c>GET /orbit/skills</c>.</summary>
public sealed record GitLabOrbitSkillSummary
{
    public string? Name { get; init; }

    public string? Version { get; init; }

    public string? Compatibility { get; init; }

    public string? Description { get; init; }
}
