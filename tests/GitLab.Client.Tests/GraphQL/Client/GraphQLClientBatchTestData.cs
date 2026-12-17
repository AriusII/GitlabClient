namespace GitLab.Client.Tests.GraphQL.Client;

internal sealed record GraphQLClientBatchTestData
{
    public GraphQLClientBatchTestProject? Project { get; init; }
}