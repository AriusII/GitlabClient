namespace GitLab.Client.Models;

/// <summary>A board column response (<c>APIEntitiesList</c>).</summary>
public sealed record GitLabBoardList
{
    public long? Id { get; init; }

    public GitLabBasicLabel? Label { get; init; }

    public int? Position { get; init; }

    public GitLabMilestone? Milestone { get; init; }

    public GitLabIteration? Iteration { get; init; }

    public GitLabSafeUser? Assignee { get; init; }

    /// <summary>
    ///     The work item status object GitLab 19.6+ returns for status lists. Null for non-status lists.
    /// </summary>
    public GitLabWorkItemStatus? Status { get; init; }

    /// <summary>
    ///     Legacy status identifier returned by older GitLab versions. GitLab 19.6+ returns
    ///     <see cref="Status" /> instead.
    /// </summary>
    public long? StatusId { get; init; }

    public int? MaxIssueCount { get; init; }

    public int? MaxIssueWeight { get; init; }

    public string? LimitMetric { get; init; }
}