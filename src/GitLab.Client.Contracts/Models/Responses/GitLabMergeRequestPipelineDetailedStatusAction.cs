namespace GitLab.Client.Models.Responses;

/// <summary>An action GitLab can render alongside a pipeline detailed status.</summary>
public sealed record GitLabMergeRequestPipelineDetailedStatusAction
{
    public string? Icon { get; init; }

    public string? Title { get; init; }

    /// <summary>Instance-relative GitLab path receiving this action.</summary>
    public string? Path { get; init; }

    /// <summary>HTTP method GitLab expects for this action, such as <c>post</c>.</summary>
    public string? Method { get; init; }

    public string? ButtonTitle { get; init; }

    public string? ConfirmationMessage { get; init; }
}