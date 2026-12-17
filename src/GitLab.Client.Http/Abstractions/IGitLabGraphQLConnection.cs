using System.Text.Json.Serialization.Metadata;

using GitLab.Client.GraphQL.Protocol;

namespace GitLab.Client.Abstractions;

/// <summary>
///     Internal GraphQL transport boundary. It deliberately exposes only a source-generated JSON operation:
///     GraphQL documents do not use REST routes, query projection, or RFC 5988 pagination.
/// </summary>
internal interface IGitLabGraphQLConnection
{
    /// <summary>
    ///     Posts one GraphQL query or mutation through GitLab's shared authenticated HTTP pipeline. HTTP
    ///     failures retain the normal GitLab exception hierarchy; a successful GraphQL response with top-level
    ///     errors is deserialized into <typeparamref name="TResponse" /> for the caller to inspect.
    /// </summary>
    Task<TResponse> ExecuteAsync<TRequest, TResponse>(
        TRequest request,
        JsonTypeInfo<TRequest> requestTypeInfo,
        JsonTypeInfo<TResponse> responseTypeInfo,
        CancellationToken cancellationToken = default);

    /// <summary>Posts a GraphQL multipart upload through the shared authenticated HTTP pipeline.</summary>
    Task<TResponse> ExecuteMultipartAsync<TResponse>(
        GitLabGraphQLRequest request,
        JsonTypeInfo<TResponse> responseTypeInfo,
        GitLabFileUpload file,
        IReadOnlyList<string> variablePaths,
        CancellationToken cancellationToken = default);
}