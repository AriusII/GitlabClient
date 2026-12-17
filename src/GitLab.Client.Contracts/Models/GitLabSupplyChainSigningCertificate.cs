namespace GitLab.Client.Models;

public sealed record GitLabSupplyChainSigningCertificate
{
    public long? Id { get; init; }
    public string? Certificate { get; init; }
    public bool? Active { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }
    public DateTimeOffset? CreatedAt { get; init; }
}
