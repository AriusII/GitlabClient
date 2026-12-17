namespace GitLab.Client.Models;

public sealed record DuoWorkflowRiskClassificationClaim
{
    public string Name { get; init; } = "";

    public string Value { get; init; } = "";

    public string? Evidence { get; init; }
}
