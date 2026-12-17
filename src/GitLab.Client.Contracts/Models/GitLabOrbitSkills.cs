namespace GitLab.Client.Models;

/// <summary>Response body for <c>GET /orbit/skills</c>.</summary>
public sealed record GitLabOrbitSkills
{
    public IReadOnlyList<GitLabOrbitSkillSummary>? Skills { get; init; }

    public string? ServerVersion { get; init; }
}
