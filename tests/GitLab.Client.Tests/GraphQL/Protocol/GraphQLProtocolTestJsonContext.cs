namespace GitLab.Client.Tests.GraphQL.Protocol;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    RespectNullableAnnotations = true)]
[JsonSerializable(typeof(GraphQlProtocolVariables))]
[JsonSerializable(typeof(GitLabGraphQlResponse<GraphQlProtocolResponseData>))]
internal sealed partial class GraphQlProtocolTestJsonContext : JsonSerializerContext;