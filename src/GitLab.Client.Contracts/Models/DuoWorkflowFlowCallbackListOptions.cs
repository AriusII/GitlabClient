namespace GitLab.Client.Models;

public sealed record DuoWorkflowFlowCallbackListOptions
{
    public int? Page { get; init; }

    public int? PerPage { get; init; }
}
