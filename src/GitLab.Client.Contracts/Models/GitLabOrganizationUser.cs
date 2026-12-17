namespace GitLab.Client.Models;

/// <summary>A user membership entry on an organization (<c>/organizations/:id/users</c>).</summary>
public sealed record GitLabOrganizationUser
{
    public long? Id { get; init; }

    public string? Username { get; init; }

    public bool? Bot { get; init; }

    public string? AccessLevel { get; init; }
}
