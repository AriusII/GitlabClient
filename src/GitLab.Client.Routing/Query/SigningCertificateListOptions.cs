using GitLab.Client.SourceGenerators;

namespace GitLab.Client.Query;

/// <summary>Paging controls for project attestation signing certificates.</summary>
[GitLabQuery]
public readonly record struct SigningCertificateListOptions
{
    public int? Page { get; init; }
    public int? PerPage { get; init; }
}
