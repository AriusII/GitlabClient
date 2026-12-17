namespace GitLab.Client.Tests.GraphQL.Client;

internal sealed record GraphQLClientTestVariables
{
    public required string FullPath { get; init; }
}