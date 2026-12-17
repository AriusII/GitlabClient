using System.Text.Json;

namespace GitLab.Client.Abstractions;

/// <summary>
///     Wraps a handful of GitLab REST operations that carry no OpenAPI tag and share no natural home
///     with any other resource client.
/// </summary>
public interface IInternalClient
{
    /// <summary>
    ///     Lists the members of a Gitaly object pool (<c>GET /internal/gitaly/object_pool_members</c>). A
    ///     Gitaly-internal RPC, not a route an ordinary API consumer calls. The spec declares no response
    ///     schema, so the answer is a raw <see cref="JsonElement" /> rather than an invented shape.
    /// </summary>
    Task<JsonElement> ListGitalyObjectPoolMembersAsync(IReadOnlyList<string> diskPaths, string storage,
        bool? upstreamOnly = null, CancellationToken cancellationToken = default);

}