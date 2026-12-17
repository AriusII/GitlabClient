namespace GitLab.Client.Tests.GraphQL.Client;

internal sealed record GraphQLClientBatchTestVariables
{
    public required string FullPath { get; init; }
}