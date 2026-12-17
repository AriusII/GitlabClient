using GitLab.Client.Abstractions;
using GitLab.Client.Domain;
using GitLab.Client.Infrastructure.Routing;
using GitLab.Client.Models;
using GitLab.Client.Query;

using GitLabJsonContext = GitLab.Client.Serialization.GitLabJsonContext;

namespace GitLab.Client.Endpoints;

internal sealed class AttestationsClient(IGitLabApiConnection connection) : IAttestationsClient
{
    public Task<GitLabFileResponse> DownloadAsync(ProjectId projectId, long attestationIid,
        CancellationToken cancellationToken = default)
    {
        return connection.GetFileAsync(
            GitLabRouteBuilder.Create("projects")
                .Segment(projectId)
                .Literal("attestations")
                .Segment(attestationIid)
                .Literal("download")
                .Build(),
            cancellationToken);
    }

    public IAsyncEnumerable<GitLabSupplyChainSigningCertificate> ListSigningCertificatesAsync(
        ProjectId projectId, SigningCertificateListOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        return connection.GetPagedAsync(
            GitLabRouteBuilder.Create("projects")
                .Segment(projectId)
                .Literal("attestations")
                .Literal("signing_certificates")
                .QueryFrom(options)
                .Build(),
            GitLabJsonContext.Default.GitLabSupplyChainSigningCertificateArray,
            cancellationToken);
    }
}