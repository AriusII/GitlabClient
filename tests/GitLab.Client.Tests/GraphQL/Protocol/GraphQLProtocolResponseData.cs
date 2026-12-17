namespace GitLab.Client.Tests.GraphQL.Protocol;

internal sealed record GraphQLProtocolResponseData
{
    public required string Title { get; init; }
}