using System.Text.Json;

namespace GitLab.Client.Models;

public sealed record GitLabAiSuggestedReviewer
{
    public GitLabBasicUser? User { get; init; }
    public string? Reason { get; init; }
    public JsonElement? ApprovalRule { get; init; }
    public DateTimeOffset? CreatedAt { get; init; }
}
