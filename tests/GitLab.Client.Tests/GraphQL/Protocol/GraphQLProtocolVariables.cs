namespace GitLab.Client.Tests.GraphQL.Protocol;

internal sealed record GraphQLProtocolVariables
{
    public required string NamespaceFullPath { get; init; }

    public required string WorkItemIid { get; init; }
}