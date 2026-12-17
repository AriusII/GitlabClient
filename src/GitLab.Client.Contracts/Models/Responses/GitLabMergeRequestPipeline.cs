namespace GitLab.Client.Models.Responses;

/// <summary>
///     A pipeline embedded in a merge request. GitLab uses the basic pipeline shape for <c>pipeline</c>
///     and the richer shape for <c>head_pipeline</c>; nullable richer members make one DTO accurately
///     represent both without coupling the merge request response to the Pipelines resource contract.
/// </summary>
public sealed record GitLabMergeRequestPipeline
{
    public long? Id { get; init; }

    public long? Iid { get; init; }

    public long? ProjectId { get; init; }

    public string? Sha { get; init; }

    public string? Ref { get; init; }

    /// <summary>Free-form pipeline state, for example <c>success</c>, <c>pending</c> or <c>failed</c>.</summary>
    public string? Status { get; init; }

    public string? Source { get; init; }

    public DateTimeOffset? CreatedAt { get; init; }

    public DateTimeOffset? UpdatedAt { get; init; }

    public Uri? WebUrl { get; init; }

    /// <summary>The commit the ref pointed to before this pipeline was created.</summary>
    public string? BeforeSha { get; init; }

    public bool? Tag { get; init; }

    public string? YamlErrors { get; init; }

    public GitLabUser? User { get; init; }

    public DateTimeOffset? StartedAt { get; init; }

    public DateTimeOffset? FinishedAt { get; init; }

    public DateTimeOffset? CommittedAt { get; init; }

    /// <summary>Seconds spent running, as GitLab's integer wire value.</summary>
    public int? Duration { get; init; }

    /// <summary>Seconds spent queued, as GitLab's integer wire value.</summary>
    public int? QueuedDuration { get; init; }

    /// <summary>Test coverage percentage, represented as an OpenAPI <c>number</c>/<c>float</c>.</summary>
    public float? Coverage { get; init; }

    public GitLabMergeRequestPipelineDetailedStatus? DetailedStatus { get; init; }

    public bool? Archived { get; init; }
}