namespace GitLab.Client.Models;

public sealed record GitLabDuoWorkflowFlowCallbackHook
{
    public long Id { get; init; }

    public string? Name { get; init; }

    public Uri? Url { get; init; }

    public bool? TokenSet { get; init; }

    public bool? SigningTokenSet { get; init; }

    public DateTimeOffset? CreatedAt { get; init; }
}
