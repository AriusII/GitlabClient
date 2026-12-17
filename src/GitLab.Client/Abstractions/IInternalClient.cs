namespace GitLab.Client.Abstractions;

/// <summary>
///     Wraps a handful of GitLab REST operations that carry no OpenAPI tag and share no natural home
///     with any other resource client.
/// </summary>
public interface IInternalClient
{
    /// <summary>
    ///     Retrieves Swagger/OpenAPI documentation.
    /// </summary>
    /// <remarks>Deprecated compatibility shim. GitLab 19.6 may remove this undocumented route.</remarks>
    [Obsolete("GitLab 19.6 may not support Swagger documentation; use the pinned OpenAPI contract tooling instead.")]
    Task<JsonElement> GetSwaggerDocumentationAsync(CancellationToken cancellationToken = default);

    /// <summary>Retrieves Swagger/OpenAPI documentation for a named API or locale.</summary>
    [Obsolete("GitLab 19.6 may not support Swagger documentation; use the pinned OpenAPI contract tooling instead.")]
    Task<JsonElement> GetSwaggerDocumentationAsync(string name, string? locale = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Lists the members of a Gitaly object pool (<c>GET /internal/gitaly/object_pool_members</c>). A
    ///     Gitaly-internal RPC, not a route an ordinary API consumer calls. The spec declares no response
    ///     schema, so the answer is a raw <see cref="JsonElement" /> rather than an invented shape.
    /// </summary>
    Task<JsonElement> ListGitalyObjectPoolMembersAsync(IReadOnlyList<string> diskPaths, string storage,
        bool? upstreamOnly = null, CancellationToken cancellationToken = default);
}