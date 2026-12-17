using System.Text.Json.Serialization;

namespace GitLab.Client.Models.Requests;

/// <summary>Request body for creating a Jira Forge user delegation token.</summary>
public sealed record CreateJiraForgeUserDelegationRequest
{
    /// <summary>Jira account id the delegation is scoped to.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required string? AccountId { get; init; }

    /// <summary>Jira site (cloud) id the delegation is scoped to.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required string? CloudId { get; init; }
}
