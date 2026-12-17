namespace GitLab.Client.Models.Responses;

/// <summary>
///     GitLab's rendered status presentation for an embedded merge request pipeline
///     (<c>DetailedStatusEntity</c> in the OpenAPI schema).
/// </summary>
public sealed record GitLabMergeRequestPipelineDetailedStatus
{
    public string? Icon { get; init; }

    public string? Text { get; init; }

    public string? Label { get; init; }

    public string? Group { get; init; }

    public string? Tooltip { get; init; }

    public bool? HasDetails { get; init; }

    /// <summary>Instance-relative path to GitLab's status details.</summary>
    public string? DetailsPath { get; init; }

    /// <summary>
    ///     The schema declares this as an object but gives no fixed property contract. Preserve it as JSON
    ///     rather than inventing a closed DTO from an illustrative example.
    /// </summary>
    public JsonElement? Illustration { get; init; }

    /// <summary>Instance-relative path to the status favicon.</summary>
    public string? Favicon { get; init; }

    public GitLabMergeRequestPipelineDetailedStatusAction? Action { get; init; }
}