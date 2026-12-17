namespace GitLab.Client.Tests.GraphQL.Protocol;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    RespectNullableAnnotations = true)]
[JsonSerializable(typeof(GraphQLProtocolVariables))]
[JsonSerializable(typeof(GitLabGraphQLResponse<GraphQLProtocolResponseData>))]
internal sealed partial class GraphQLProtocolTestJsonContext : JsonSerializerContext;