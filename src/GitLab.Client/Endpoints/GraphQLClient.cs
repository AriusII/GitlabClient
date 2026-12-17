namespace GitLab.Client.Endpoints;

/// <summary>
///     Direct GraphQL endpoint client. Document-specific response metadata remains caller-supplied while the
///     protocol envelope itself always uses the library's dedicated source-generated context.
/// </summary>
internal sealed class GraphQLClient : IGraphQLClient
{
    private const string SubscriptionOperationPrefix = "subscription";
    private readonly IGitLabGraphQLConnection connection;

    public GraphQLClient(IGitLabGraphQLConnection connection)
    {
        this.connection = connection;
        WorkItems = new GraphQLWorkItemsClient(this);
    }

    internal static IReadOnlyDictionary<string, string> CuratedSchemaDocuments =>
        GraphQLWorkItemsDocuments.CuratedSchemaDocuments;

    public IGraphQLWorkItemsClient WorkItems { get; }

    public Task<GitLabGraphQLResponse<TData>> ExecuteAsync<TVariables, TData>(
        string query,
        TVariables variables,
        JsonTypeInfo<TVariables> variablesTypeInfo,
        JsonTypeInfo<GitLabGraphQLResponse<TData>> responseTypeInfo,
        string? operationName = null,
        CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(
            GitLabGraphQLRequest.Create(query, variables, variablesTypeInfo, operationName),
            responseTypeInfo,
            cancellationToken);
    }

    public Task<GitLabGraphQLResponse<TData>> ExecuteAsync<TData>(
        string query,
        JsonTypeInfo<GitLabGraphQLResponse<TData>> responseTypeInfo,
        string? operationName = null,
        CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(
            GitLabGraphQLRequest.CreateQuery(query, operationName),
            responseTypeInfo,
            cancellationToken);
    }

    public Task<GitLabGraphQLResponse<TData>> ExecuteAsync<TData>(
        GitLabGraphQLRequest request,
        JsonTypeInfo<GitLabGraphQLResponse<TData>> responseTypeInfo,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(responseTypeInfo);
        ValidateRequest(request);

        // A GraphQL HTTP 200 can hold both partial data and top-level errors. The connection deliberately
        // only maps non-success HTTP responses to transport exceptions, so this envelope is returned intact.
        return connection.ExecuteAsync(
            request,
            GitLabGraphQLJsonContext.Default.GitLabGraphQLRequest,
            responseTypeInfo,
            cancellationToken);
    }

    public Task<GitLabGraphQLResponse<TData>[]> ExecuteBatchAsync<TData>(
        IReadOnlyList<GitLabGraphQLRequest> requests,
        JsonTypeInfo<GitLabGraphQLResponse<TData>[]> responseTypeInfo,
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
        GitLabGraphQLRequest[] multiplexedRequests = new GitLabGraphQLRequest[requests.Count];
        for (int index = 0; index < multiplexedRequests.Length; index++)
        {
            GitLabGraphQLRequest request = requests[index];
            ArgumentNullException.ThrowIfNull(request);
            ValidateRequest(request);
            multiplexedRequests[index] = request;
        }

        // GitLab preserves multiplex response order. Do not flatten envelopes: a response may carry both partial
        // data and top-level GraphQL errors and consumers need that information per submitted document.
        return connection.ExecuteAsync(
            multiplexedRequests,
            GitLabGraphQLJsonContext.Default.GitLabGraphQLRequestArray,
            responseTypeInfo,
            cancellationToken);
    }

    public Task<GitLabGraphQLResponse<TData>> ExecuteMultipartAsync<TData>(
        GitLabGraphQLRequest request,
        GitLabFileUpload file,
        IReadOnlyList<string> variablePaths,
        JsonTypeInfo<GitLabGraphQLResponse<TData>> responseTypeInfo,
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

        return connection.ExecuteMultipartAsync(
            request,
            responseTypeInfo,
            file,
            variablePaths,
            cancellationToken);
    }

    private static void ValidateRequest(GitLabGraphQLRequest request)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Query, nameof(GitLabGraphQLRequest.Query));

        if (IsSubscriptionDocument(request.Query))
        {
            throw new NotSupportedException(
                "GitLab GraphQL subscriptions are not supported over HTTP. Use Action Cable GraphqlChannel at /-/cable.");
        }
    }

    private static bool IsSubscriptionDocument(string query)
    {
        ReadOnlySpan<char> remaining = query.AsSpan().TrimStart();

        while (!remaining.IsEmpty && remaining[0] == '#')
        {
            int newlineIndex = remaining.IndexOfAny('\r', '\n');
            if (newlineIndex < 0)
            {
                return false;
            }

            remaining = remaining[(newlineIndex + 1)..].TrimStart();
        }

        return remaining.StartsWith(SubscriptionOperationPrefix.AsSpan(), StringComparison.Ordinal);
    }
}