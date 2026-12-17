namespace GitLab.Client.Models;

/// <summary>Runtime environment key returned by <c>GET /jobs/:id/runtime_environment_key</c>.</summary>
public sealed record GitLabRuntimeEnvironmentKey
{
    public string? RuntimeEnvironmentKey { get; init; }
}
