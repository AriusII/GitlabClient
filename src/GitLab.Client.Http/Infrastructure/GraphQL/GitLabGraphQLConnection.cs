using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;

using GitLab.Client.Abstractions;
using GitLab.Client.Configuration;
using GitLab.Client.GraphQL.Protocol;

using Microsoft.Extensions.Options;

using GitLabGraphQLJsonContext = GitLab.Client.GraphQL.Serialization.GitLabGraphQLJsonContext;

namespace GitLab.Client.Infrastructure.GraphQL;

/// <summary>
///     GraphQL's thin transport adapter over the shared GitLab HTTP connection. It intentionally delegates
///     to the regular POST path, preserving authentication, rate-limit observation, timeout handling and the
///     existing no-write-retry policy without introducing a second <see cref="HttpClient" /> pipeline.
/// </summary>
internal sealed class GitLabGraphQLConnection : IGitLabGraphQLConnection
{
    private readonly IGitLabApiConnection _connection;
    private readonly IOptionsMonitor<GitLabClientOptions> _options;

    public GitLabGraphQLConnection(IGitLabApiConnection connection, IOptionsMonitor<GitLabClientOptions> options)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(options);

        _connection = connection;
        _options = options;
    }

    public Task<TResponse> ExecuteAsync<TRequest, TResponse>(
        TRequest request,
        JsonTypeInfo<TRequest> requestTypeInfo,
        JsonTypeInfo<TResponse> responseTypeInfo,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestTypeInfo);
        ArgumentNullException.ThrowIfNull(responseTypeInfo);

        // Read CurrentValue for every operation so configuration reloads update an explicit GraphQL endpoint
        // in the same way the named HttpClient updates its REST BaseAddress and timeout.
        Uri endpoint = GitLabGraphQLEndpoint.Resolve(_options.CurrentValue);

        // POST is deliberately used once. GitLabRetryHandler retries only safe HTTP methods, so a mutation is
        // never automatically replayed after an ambiguous transient response.
        return _connection.PostAsync(endpoint, request, requestTypeInfo, responseTypeInfo, cancellationToken);
    }

    public Task<TResponse> ExecuteMultipartAsync<TResponse>(
        GitLabGraphQLRequest request,
        JsonTypeInfo<TResponse> responseTypeInfo,
        GitLabFileUpload file,
        IReadOnlyList<string> variablePaths,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(responseTypeInfo);
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(variablePaths);

        if (variablePaths.Count == 0)
        {
            throw new ArgumentException("At least one GraphQL variable path is required.", nameof(variablePaths));
        }

        Uri endpoint = GitLabGraphQLEndpoint.Resolve(_options.CurrentValue);
        JsonObject operations = JsonNode
                                    .Parse(JsonSerializer.Serialize(request,
                                        GitLabGraphQLJsonContext.Default.GitLabGraphQLRequest))
                                    ?.AsObject()
                                ?? throw new JsonException(
                                    "GraphQL multipart operations payload must be a JSON object.");

        foreach (string variablePath in variablePaths)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(variablePath);

            if (!TrySetMultipartVariableToNull(operations, variablePath))
            {
                throw new ArgumentException(
                    $"GraphQL multipart variable path '{variablePath}' was not found in request variables.",
                    nameof(variablePaths));
            }
        }

        JsonObject map = new()
        {
            ["0"] = new JsonArray(variablePaths
                .Select(path => JsonValue.Create(path))
                .ToArray())
        };
        string operationsJson = operations.ToJsonString();
        string mapJson = map.ToJsonString();
        GitLabFileUpload multipartFile = file with { FieldName = "0" };

        return _connection.PostFileAsync(
            endpoint,
            multipartFile,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["operations"] = operationsJson, ["map"] = mapJson
            },
            responseTypeInfo,
            cancellationToken);
    }

    private static bool TrySetMultipartVariableToNull(JsonObject operations, string variablePath)
    {
        string[] segments = variablePath.Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length < 2 || !string.Equals(segments[0], "variables", StringComparison.Ordinal))
        {
            return false;
        }

        JsonNode? current = operations;
        for (int index = 0; index < segments.Length - 1; index++)
        {
            if (!TryGetChildNode(current, segments[index], out current))
            {
                return false;
            }
        }

        return TrySetChildNodeToNull(current, segments[^1]);
    }

    private static bool TryGetChildNode(JsonNode? node, string segment, out JsonNode? child)
    {
        switch (node)
        {
            case JsonObject jsonObject:
                return jsonObject.TryGetPropertyValue(segment, out child);

            case JsonArray jsonArray
                when int.TryParse(segment, out int index) && index >= 0 && index < jsonArray.Count:
                child = jsonArray[index];
                return true;

            default:
                child = null;
                return false;
        }
    }

    private static bool TrySetChildNodeToNull(JsonNode? node, string segment)
    {
        switch (node)
        {
            case JsonObject jsonObject:
                if (!jsonObject.ContainsKey(segment))
                {
                    return false;
                }

                jsonObject[segment] = null;
                return true;

            case JsonArray jsonArray
                when int.TryParse(segment, out int index) && index >= 0 && index < jsonArray.Count:
                jsonArray[index] = null;
                return true;

            default:
                return false;
        }
    }
}