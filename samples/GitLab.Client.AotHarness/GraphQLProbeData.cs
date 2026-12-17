using System.Text.Json.Serialization;

namespace GitLab.Client.AotHarness;

internal sealed record GraphQLProbeData
{
    [JsonPropertyName("project")] public required GraphQLProbeProject Project { get; init; }
}