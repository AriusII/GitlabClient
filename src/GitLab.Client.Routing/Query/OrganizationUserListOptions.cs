using GitLab.Client.SourceGenerators;

namespace GitLab.Client.Query;

/// <summary>Filters for listing users in an organization (<c>GET /organizations/:id/users</c>).</summary>
[GitLabQuery]
public readonly record struct OrganizationUserListOptions
{
    /// <summary>Pagination method. GitLab currently supports only <c>keyset</c>.</summary>
    public string? Pagination { get; init; }

    /// <summary>Cursor for fetching the next page when keyset pagination is used.</summary>
    public string? Cursor { get; init; }

    /// <summary>Sort column. GitLab currently supports only <c>id</c>.</summary>
    public string? OrderBy { get; init; }

    /// <summary>Sort direction: <c>asc</c> or <c>desc</c>.</summary>
    public string? Sort { get; init; }

    /// <summary>Maximum users GitLab returns per page.</summary>
    public int? PerPage { get; init; }
}
