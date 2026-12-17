namespace GitLab.Client.AotHarness;

internal sealed record GraphQlProbeProject
{
    [JsonPropertyName("name")] public required string Name { get; init; }
}