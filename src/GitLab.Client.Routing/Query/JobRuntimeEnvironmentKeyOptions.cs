namespace GitLab.Client.Query;

/// <summary>Optional query parameters for <c>GET /jobs/:id/runtime_environment_key</c>.</summary>
public readonly record struct JobRuntimeEnvironmentKeyOptions
{
    /// <summary>Authentication token of the job when using job-token auth.</summary>
    public string? Token { get; init; }
}
