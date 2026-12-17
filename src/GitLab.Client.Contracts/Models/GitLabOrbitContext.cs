namespace GitLab.Client.Models;

/// <summary>Response body for <c>POST /orbit/context</c>.</summary>
public sealed record GitLabOrbitContext
{
    /// <summary>Orbit context format version.</summary>
    public string? Version { get; init; }

    /// <summary>Resolved entities for the requested token list.</summary>
    public IReadOnlyList<GitLabOrbitContextEntity>? Entities { get; init; }
}
