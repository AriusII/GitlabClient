namespace GitLab.Client.Models;

public sealed record SubmitDuoWorkflowRiskClassificationRequest
{
    public string ProjectId { get; init; } = "";

    public long MergeRequestIid { get; init; }

    public string DiffSha { get; init; } = "";

    public IReadOnlyList<DuoWorkflowRiskClassificationClaim> Claims { get; init; } = [];

    public string? Summary { get; init; }
}
