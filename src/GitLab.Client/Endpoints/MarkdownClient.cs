namespace GitLab.Client.Endpoints;

internal sealed class MarkdownClient(IGitLabApiConnection connection) : IMarkdownClient
{
    public Task<GitLabRenderedMarkdown> RenderAsync(RenderMarkdownRequest request,
        CancellationToken cancellationToken = default)
    {
        return connection.PostAsync(
            GitLabRouteBuilder.Create("markdown").Build(),
            request,
            GitLabJsonContext.Default.RenderMarkdownRequest,
            GitLabJsonContext.Default.GitLabRenderedMarkdown,
            cancellationToken);
    }
}