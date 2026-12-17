using System.Text.Json.Serialization;

namespace GitLab.Client.Models.Requests;

/// <summary>Body of <c>POST /ai/duo_workflows/tools/risk_assessment/results</c>.</summary>
public sealed record SubmitDuoWorkflowRiskAssessmentRequest
{
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required string? ProjectId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required long? MergeRequestIid { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required string? DiffSha { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required long? WorkflowId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required IReadOnlyList<DuoWorkflowRiskAssessmentClaim>? Claims { get; init; }

    public string? Summary { get; init; }
}
