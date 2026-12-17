namespace GitLab.Client.Tests.Infrastructure.Http;

internal sealed record FormTransportRequest
{
    public required FormTransportMode Mode { get; init; }

    public required DateTimeOffset OccurredAt { get; init; }

    public required IReadOnlyList<string> Tags { get; init; }

    public required FormTransportSettings Settings { get; init; }

    public string? Omitted { get; init; }
}