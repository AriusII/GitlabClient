namespace GitLab.Client.Endpoints;

internal sealed class RolloutsClient(IGitLabApiConnection connection) : IRolloutsClient
{
    public Task<GitLabCdRollout> IngestEventAsync(long id, IngestRolloutEventRequest request,
        CancellationToken cancellationToken = default)
    {
        return connection.PostAsync(
            GitLabRouteBuilder.Create("rollouts")
                .Segment(id)
                .Build(),
            request,
            GitLabJsonContext.Default.IngestRolloutEventRequest,
            GitLabJsonContext.Default.GitLabCdRollout,
            cancellationToken);
    }
}