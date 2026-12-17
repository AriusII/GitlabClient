namespace GitLab.Client.Tests.GraphQL.Client;

internal sealed record GraphQlClientTestVariables
{
    public required string FullPath { get; init; }
}