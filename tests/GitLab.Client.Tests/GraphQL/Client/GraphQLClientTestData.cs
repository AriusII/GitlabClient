namespace GitLab.Client.Tests.GraphQL.Client;

internal sealed record GraphQlClientTestData
{
    public GraphQlClientTestProject? Project { get; init; }
}