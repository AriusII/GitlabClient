namespace GitLab.Client.Tests.GraphQL.Protocol;

internal sealed record GraphQlProtocolResponseData
{
    public required string Title { get; init; }
}