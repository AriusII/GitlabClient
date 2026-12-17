namespace GitLab.Client.Models.Requests;

public sealed record SuggestedReviewer
{
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required long? UserId { get; init; }

    public string? Reason { get; init; }
    public long? ApprovalRuleId { get; init; }
    public required string ApprovalRuleType { get; init; }
}