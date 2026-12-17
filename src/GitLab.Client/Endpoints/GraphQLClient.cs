namespace GitLab.Client.Endpoints;

/// <summary>
///     Direct GraphQL endpoint client. Document-specific response metadata remains caller-supplied while the
///     protocol envelope itself always uses the library's dedicated source-generated context.
/// </summary>
internal sealed class GraphQlClient : IGraphQlClient
{
    private const string SubscriptionOperationPrefix = "subscription";
    private readonly IGitLabGraphQlConnection _connection;

    public GraphQlClient(IGitLabGraphQlConnection connection)
    {
        _connection = connection;
        WorkItems = new GraphQlWorkItemsClient(this);
    }

    internal static IReadOnlyDictionary<string, string> CuratedSchemaDocuments =>
        GraphQlWorkItemsDocuments.CuratedSchemaDocuments;

    public IGraphQlWorkItemsClient WorkItems { get; }

    public Task<GitLabGraphQlResponse<TData>> ExecuteAsync<TVariables, TData>(
        string query,
        TVariables variables,
        JsonTypeInfo<TVariables> variablesTypeInfo,
        JsonTypeInfo<GitLabGraphQlResponse<TData>> responseTypeInfo,
        string? operationName = null,
        CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(
            GitLabGraphQlRequest.Create(query, variables, variablesTypeInfo, operationName),
            responseTypeInfo,
            cancellationToken);
    }

    public Task<GitLabGraphQlResponse<TData>> ExecuteAsync<TData>(
        string query,
        JsonTypeInfo<GitLabGraphQlResponse<TData>> responseTypeInfo,
        string? operationName = null,
        CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(
            GitLabGraphQlRequest.CreateQuery(query, operationName),
            responseTypeInfo,
            cancellationToken);
    }

    public Task<GitLabGraphQlResponse<TData>> ExecuteAsync<TData>(
        GitLabGraphQlRequest request,
        JsonTypeInfo<GitLabGraphQlResponse<TData>> responseTypeInfo,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(responseTypeInfo);
        ValidateRequest(request);

        // A GraphQL HTTP 200 can hold both partial data and top-level errors. The connection deliberately
        // only maps non-success HTTP responses to transport exceptions, so this envelope is returned intact.
        return _connection.ExecuteAsync(
            request,
            GitLabGraphQLJsonContext.Default.GitLabGraphQlRequest,
            responseTypeInfo,
            cancellationToken);
    }

    public Task<GitLabGraphQlResponse<TData>[]> ExecuteBatchAsync<TData>(
        IReadOnlyList<GitLabGraphQlRequest> requests,
        JsonTypeInfo<GitLabGraphQlResponse<TData>[]> responseTypeInfo,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requests);
        ArgumentNullException.ThrowIfNull(responseTypeInfo);

        if (requests.Count == 0)
        {
            throw new ArgumentException("At least one GraphQL request is required.", nameof(requests));
        }

        // The GraphQL endpoint accepts a JSON array for server-side multiplexing. Copy into the concrete array
        // registered in the source-generated context; serializing IReadOnlyList<T> would need a separate runtime
        // contract and weaken the AOT guarantee.
        GitLabGraphQlRequest[] multiplexedRequests = new GitLabGraphQlRequest[requests.Count];
        for (int index = 0; index < multiplexedRequests.Length; index++)
        {
            GitLabGraphQlRequest request = requests[index];
            ArgumentNullException.ThrowIfNull(request);
            ValidateRequest(request);
            multiplexedRequests[index] = request;
        }

        // GitLab preserves multiplex response order. Do not flatten envelopes: a response may carry both partial
        // data and top-level GraphQL errors and consumers need that information per submitted document.
        return _connection.ExecuteAsync(
            multiplexedRequests,
            GitLabGraphQLJsonContext.Default.GitLabGraphQlRequestArray,
            responseTypeInfo,
            cancellationToken);
    }

    public Task<GitLabGraphQlResponse<TData>> ExecuteMultipartAsync<TData>(
        GitLabGraphQlRequest request,
        GitLabFileUpload file,
        IReadOnlyList<string> variablePaths,
        JsonTypeInfo<GitLabGraphQlResponse<TData>> responseTypeInfo,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(variablePaths);
        ArgumentNullException.ThrowIfNull(responseTypeInfo);
        ValidateRequest(request);

        if (variablePaths.Count == 0)
        {
            throw new ArgumentException("At least one GraphQL variable path is required.", nameof(variablePaths));
        }

        foreach (string variablePath in variablePaths)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(variablePath);
        }

        return _connection.ExecuteMultipartAsync(
            request,
            responseTypeInfo,
            file,
            variablePaths,
            cancellationToken);
    }

    private static void ValidateRequest(GitLabGraphQlRequest request)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Query, nameof(GitLabGraphQlRequest.Query));

        if (IsSubscriptionDocument(request.Query))
        {
            throw new NotSupportedException(
                "GitLab GraphQL subscriptions are not supported over HTTP. Use Action Cable GraphqlChannel at /-/cable.");
        }
    }

    private static bool IsSubscriptionDocument(string query)
    {
        bool inBlockString = false;
        bool inLineComment = false;
        bool inQuotedString = false;

        for (int index = 0; index < query.Length; index++)
        {
            char current = query[index];

            if (inLineComment)
            {
                if (current is '\r' or '\n')
                {
                    inLineComment = false;
                }

                continue;
            }

            if (inQuotedString)
            {
                if (current == '\\')
                {
                    index++;
                }
                else if (current == '"')
                {
                    if (index + 2 < query.Length && query[index + 1] == '"' && query[index + 2] == '"')
                    {
                        inBlockString = false;
                        index += 2;
                    }
                    else
                    {
                        inQuotedString = false;
                    }
                }

                continue;
            }

            if (inBlockString)
            {
                if (current == '"' && index + 2 < query.Length && query[index + 1] == '"' &&
                    query[index + 2] == '"')
                {
                    inBlockString = false;
                    index += 2;
                }

                continue;
            }

            if (current == '#')
            {
                inLineComment = true;
                continue;
            }

            if (current == '"')
            {
                if (index + 2 < query.Length && query[index + 1] == '"' && query[index + 2] == '"')
                {
                    inBlockString = true;
                    index += 2;
                }
                else
                {
                    inQuotedString = true;
                }

                continue;
            }

            if (MatchesSubscriptionKeyword(query, index))
            {
                return true;
            }
        }

        return false;
    }

    private static bool MatchesSubscriptionKeyword(string query, int index)
    {
        if (!query.AsSpan(index).StartsWith(SubscriptionOperationPrefix.AsSpan(), StringComparison.Ordinal))
        {
            return false;
        }

        bool startsAtBoundary = index == 0 || !char.IsLetterOrDigit(query[index - 1]) && query[index - 1] != '_';
        int end = index + SubscriptionOperationPrefix.Length;
        bool endsAtBoundary = end == query.Length ||
                              !char.IsLetterOrDigit(query[end]) && query[end] != '_';
        return startsAtBoundary && endsAtBoundary;
    }
}