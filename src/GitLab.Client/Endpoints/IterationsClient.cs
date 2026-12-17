namespace GitLab.Client.Endpoints;

internal sealed class IterationsClient(IGitLabApiConnection connection) : IIterationsClient
{
    public IAsyncEnumerable<GitLabIteration> ListForGroupAsync(GroupId groupId, IterationListOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        return connection.GetPagedAsync(
            GitLabRouteBuilder.Create("groups")
                .Segment(groupId)
                .Literal("iterations")
                .QueryFrom(options)
                .Build(),
            GitLabJsonContext.Default.GitLabIterationArray,
            cancellationToken);
    }

    public IAsyncEnumerable<GitLabIteration> ListForProjectAsync(ProjectId projectId,
        IterationListOptions? options = null, CancellationToken cancellationToken = default)
    {
        return connection.GetPagedAsync(
            GitLabRouteBuilder.Create("projects")
                .Segment(projectId)
                .Literal("iterations")
                .QueryFrom(options)
                .Build(),
            GitLabJsonContext.Default.GitLabIterationArray,
            cancellationToken);
    }
}