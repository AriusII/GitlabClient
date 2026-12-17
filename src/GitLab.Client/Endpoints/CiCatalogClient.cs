namespace GitLab.Client.Endpoints;

internal sealed class CiCatalogClient(IGitLabApiConnection connection) : ICiCatalogClient
{
    public Task<GitLabCiCatalogPublishResult> PublishAsync(ProjectId projectId, CiCatalogPublishRequest request,
        CancellationToken cancellationToken = default)
    {
        return connection.PostAsync(
            GitLabRouteBuilder.Create("projects")
                .Segment(projectId)
                .Literal("catalog")
                .Literal("publish")
                .Build(),
            request,
            GitLabJsonContext.Default.CiCatalogPublishRequest,
            GitLabJsonContext.Default.GitLabCiCatalogPublishResult,
            cancellationToken);
    }
}