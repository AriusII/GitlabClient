namespace GitLab.Client.Tests.GraphQL.Client;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(GraphQlClientBatchTestVariables))]
[JsonSerializable(typeof(GitLabGraphQlResponse<GraphQlClientBatchTestData>[]))]
internal sealed partial class GraphQlClientBatchTestJsonContext : JsonSerializerContext;