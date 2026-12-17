using System.Text.Json.Serialization;

namespace GitLab.Client.Models;

/// <summary>One categorical claim submitted by the Duo risk assessment tool.</summary>
public sealed record DuoWorkflowRiskAssessmentClaim
{
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required string? Name { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required string? Value { get; init; }

    public string? Evidence { get; init; }
}
