namespace GitLab.Client.AotHarness;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    RespectNullableAnnotations = true)]
[JsonSerializable(typeof(RestProbePayload))]
[JsonSerializable(typeof(GraphQlProbeVariables))]
[JsonSerializable(typeof(GitLabGraphQlResponse<GraphQlProbeData>))]
internal sealed partial class HarnessJsonContext : JsonSerializerContext;