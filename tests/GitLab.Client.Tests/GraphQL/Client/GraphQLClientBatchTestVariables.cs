namespace GitLab.Client.Tests.GraphQL.Client;

internal sealed record GraphQlClientBatchTestVariables
{
    public required string FullPath { get; init; }
}