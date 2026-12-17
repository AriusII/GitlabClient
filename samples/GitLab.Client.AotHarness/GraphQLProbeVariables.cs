using System.Text.Json.Serialization;

namespace GitLab.Client.AotHarness;

internal sealed record GraphQLProbeVariables
{
    [JsonPropertyName("fullPath")] public required string FullPath { get; init; }
}