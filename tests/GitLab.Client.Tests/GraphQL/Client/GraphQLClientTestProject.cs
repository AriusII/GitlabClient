namespace GitLab.Client.Tests.GraphQL.Client;

internal sealed record GraphQLClientTestProject
{
    public required string Name { get; init; }
}