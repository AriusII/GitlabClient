namespace GitLab.Client.Models;

public sealed record RegisterDuoWorkflowFlowCallbackRequest
{
    public string? Name { get; init; }

    public Uri Url { get; init; } = new("https://example.invalid");

    public string? Token { get; init; }

    public string? SigningToken { get; init; }
}
