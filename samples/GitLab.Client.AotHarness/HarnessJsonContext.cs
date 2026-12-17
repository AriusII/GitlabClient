using System.Text.Json.Serialization;

using GitLab.Client.GraphQL.Protocol;

namespace GitLab.Client.AotHarness;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    RespectNullableAnnotations = true)]
[JsonSerializable(typeof(RestProbePayload))]
[JsonSerializable(typeof(GraphQLProbeVariables))]
[JsonSerializable(typeof(GitLabGraphQLResponse<GraphQLProbeData>))]
internal sealed partial class HarnessJsonContext : JsonSerializerContext;