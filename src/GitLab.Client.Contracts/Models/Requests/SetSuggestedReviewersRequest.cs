namespace GitLab.Client.Models.Requests;

/// <summary>Replaces the AI-recommended reviewers persisted for a merge request.</summary>
public sealed record SetSuggestedReviewersRequest
{
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required IReadOnlyList<SuggestedReviewer>? Suggestions { get; init; }
}