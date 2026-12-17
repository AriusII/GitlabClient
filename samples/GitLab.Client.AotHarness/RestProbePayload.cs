using System.Text.Json.Serialization;

namespace GitLab.Client.AotHarness;

internal sealed record RestProbePayload
{
    [JsonPropertyName("value")] public required string Value { get; init; }
}