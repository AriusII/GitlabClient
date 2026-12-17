namespace GitLab.Client.AotHarness;

internal sealed record GraphQLProbeProject
{
    [JsonPropertyName("name")] public required string Name { get; init; }
}