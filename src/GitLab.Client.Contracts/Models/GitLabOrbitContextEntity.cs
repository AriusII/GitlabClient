using System.Text.Json;

namespace GitLab.Client.Models;

/// <summary>One token-resolution entry in an Orbit context response.</summary>
public sealed record GitLabOrbitContextEntity
{
    public string? Token { get; init; }

    public string? ResolvedToken { get; init; }

    public string? Type { get; init; }

    public string? Id { get; init; }

    public bool? Found { get; init; }

    public JsonElement? Summary { get; init; }

    public JsonElement? Error { get; init; }

    public JsonElement? Expansion { get; init; }
}
