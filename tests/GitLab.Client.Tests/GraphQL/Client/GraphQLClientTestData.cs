namespace GitLab.Client.Tests.GraphQL.Client;

internal sealed record GraphQLClientTestData
{
    public GraphQLClientTestProject? Project { get; init; }
}