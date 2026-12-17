namespace GitLab.Client.AotHarness;

internal sealed record GraphQlProbeData
{
    [JsonPropertyName("project")] public required GraphQlProbeProject Project { get; init; }
}