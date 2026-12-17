namespace GitLab.Client.AotHarness;

internal sealed record GraphQlProbeVariables
{
    [JsonPropertyName("fullPath")] public required string FullPath { get; init; }
}