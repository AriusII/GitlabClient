namespace GitLab.Client.Endpoints;

internal sealed class InternalClient(IGitLabApiConnection connection) : IInternalClient
{
    /// <summary>
    ///     A Gitaly-internal RPC (<c>/internal/gitaly/...</c>), not a public consumer route - Gitaly calls
    ///     this back into Rails when deduplicating forks via object pools. The spec declares no response
    ///     schema, so the answer is a raw <see cref="JsonElement" /> rather than an invented shape.
    /// </summary>
    public Task<JsonElement> ListGitalyObjectPoolMembersAsync(IReadOnlyList<string> diskPaths, string storage,
        bool? upstreamOnly = null, CancellationToken cancellationToken = default)
    {
        return connection.GetAsync(
            GitLabRouteBuilder.Create("internal")
                .Literal("gitaly")
                .Literal("object_pool_members")
                .Query("disk_paths", diskPaths)
                .Query("storage", storage)
                .Query("upstream_only", upstreamOnly)
                .Build(),
            GitLabJsonContext.Default.JsonElement,
            cancellationToken);
    }

    [Obsolete("GitLab 19.6 may not support Swagger documentation; use the pinned OpenAPI contract tooling instead.")]
    public Task<JsonElement> GetSwaggerDocumentationAsync(CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("The Swagger documentation route is not part of the pinned GitLab 19.6 contract.");
    }

    [Obsolete("GitLab 19.6 may not support Swagger documentation; use the pinned OpenAPI contract tooling instead.")]
    public Task<JsonElement> GetSwaggerDocumentationAsync(string name, string? locale = null,
        CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("The Swagger documentation route is not part of the pinned GitLab 19.6 contract.");
    }
}