namespace GitLab.Client.Models;

/// <summary>Response body for <c>GET /orbit/skills/:name</c>.</summary>
public sealed record GitLabOrbitSkill
{
    public string? Name { get; init; }

    public string? Version { get; init; }

    public string? Compatibility { get; init; }

    public string? ServerVersion { get; init; }

    public IReadOnlyList<GitLabOrbitSkillFile>? Files { get; init; }
}
