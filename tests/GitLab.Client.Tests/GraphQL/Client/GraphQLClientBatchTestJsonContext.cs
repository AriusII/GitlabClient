namespace GitLab.Client.Tests.GraphQL.Client;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(GraphQLClientBatchTestVariables))]
[JsonSerializable(typeof(GitLabGraphQLResponse<GraphQLClientBatchTestData>[]))]
internal sealed partial class GraphQLClientBatchTestJsonContext : JsonSerializerContext;