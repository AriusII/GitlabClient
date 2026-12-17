using System.Text.Json.Serialization;

using GitLab.Client.GraphQL.Protocol;

namespace GitLab.Client.Tests.GraphQL.Client;

// This deliberately mirrors a consuming application's context: the public GraphQL escape hatch accepts the
// exact response metadata selected by its document, so it remains Native-AOT-safe without library-side dynamic
// JSON contracts.
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(GraphQLClientTestVariables))]
[JsonSerializable(typeof(GraphQLClientMultipartTestVariables))]
[JsonSerializable(typeof(GitLabGraphQLResponse<GraphQLClientTestData>))]
internal sealed partial class GraphQLClientTestJsonContext : JsonSerializerContext;