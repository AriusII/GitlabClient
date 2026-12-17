using System.Text.Json.Serialization.Metadata;

using GitLab.Client.Abstractions;

namespace GitLab.Client.Infrastructure.Http;

/// <summary>
///     Strongly-typed form counterparts for the dictionary transport methods. This assembly exposes them to the
///     facade through <c>InternalsVisibleTo</c>, so endpoint implementations can reuse their request DTO and
///     source-generated <see cref="JsonTypeInfo{T}" /> rather than hand-maintaining form-field projections.
/// </summary>
internal static class GitLabApiConnectionFormExtensions
{
    extension(IGitLabApiConnection connection)
    {
        internal Task<TResponse> PostMultipartFormAsync<TRequest, TResponse>(Uri requestUri,
            TRequest request,
            JsonTypeInfo<TRequest> requestTypeInfo,
            JsonTypeInfo<TResponse> responseTypeInfo,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(connection);

            return connection.PostMultipartFormAsync(requestUri, GitLabFormFields.FromRequest(request, requestTypeInfo),
                responseTypeInfo, cancellationToken);
        }

        internal Task PostMultipartFormAsync<TRequest>(Uri requestUri,
            TRequest request,
            JsonTypeInfo<TRequest> requestTypeInfo,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(connection);

            return connection.PostMultipartFormAsync(requestUri, GitLabFormFields.FromRequest(request, requestTypeInfo),
                cancellationToken);
        }

        internal Task<TResponse> PutMultipartFormAsync<TRequest, TResponse>(Uri requestUri,
            TRequest request,
            JsonTypeInfo<TRequest> requestTypeInfo,
            JsonTypeInfo<TResponse> responseTypeInfo,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(connection);

            return connection.PutMultipartFormAsync(requestUri, GitLabFormFields.FromRequest(request, requestTypeInfo),
                responseTypeInfo, cancellationToken);
        }

        internal Task PutMultipartFormAsync<TRequest>(Uri requestUri,
            TRequest request,
            JsonTypeInfo<TRequest> requestTypeInfo,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(connection);

            return connection.PutMultipartFormAsync(requestUri, GitLabFormFields.FromRequest(request, requestTypeInfo),
                cancellationToken);
        }

        internal Task<TResponse> PostUrlEncodedFormAsync<TRequest, TResponse>(Uri requestUri,
            TRequest request,
            JsonTypeInfo<TRequest> requestTypeInfo,
            JsonTypeInfo<TResponse> responseTypeInfo,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(connection);

            return connection.PostUrlEncodedFormAsync(requestUri,
                GitLabFormFields.FromRequest(request, requestTypeInfo),
                responseTypeInfo, cancellationToken);
        }
    }
}