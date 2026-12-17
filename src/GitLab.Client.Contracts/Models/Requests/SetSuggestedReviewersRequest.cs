using System.Text.Json.Serialization;

namespace GitLab.Client.Models.Requests;

/// <summary>Replaces the AI-recommended reviewers persisted for a merge request.</summary>
public sealed record SetSuggestedReviewersRequest
{
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required IReadOnlyList<SuggestedReviewer>? Suggestions { get; init; }
}

public sealed record SuggestedReviewer
{
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required long? UserId { get; init; }
    public string? Reason { get; init; }
    public long? ApprovalRuleId { get; init; }
    public required string ApprovalRuleType { get; init; }
}
