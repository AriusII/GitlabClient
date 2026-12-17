namespace GitLab.Client.Tests.GraphQL.Client;

internal sealed record GraphQLClientMultipartTestVariables
{
    public required string FullPath { get; init; }
    public required string File { get; init; }
}