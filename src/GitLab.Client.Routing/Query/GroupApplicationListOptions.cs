using GitLab.Client.SourceGenerators;

namespace GitLab.Client.Query;

/// <summary>Pagination controls for listing group-owned OAuth applications (<c>GET /groups/:id/applications</c>).</summary>
[GitLabQuery]
public readonly record struct GroupApplicationListOptions
{
    /// <summary>One-based page at which the asynchronous stream starts.</summary>
    public int? Page { get; init; }

    /// <summary>Maximum applications GitLab returns in each page.</summary>
    public int? PerPage { get; init; }
}
