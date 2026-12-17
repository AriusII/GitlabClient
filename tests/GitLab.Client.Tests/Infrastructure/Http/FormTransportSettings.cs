namespace GitLab.Client.Tests.Infrastructure.Http;

internal sealed record FormTransportSettings
{
    public required bool Enabled { get; init; }

    public required int Limit { get; init; }
}