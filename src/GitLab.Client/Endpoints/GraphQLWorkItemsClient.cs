namespace GitLab.Client.Endpoints;

internal sealed class GraphQLWorkItemsClient(IGraphQLClient graphQLClient) : IGraphQLWorkItemsClient
{
    public Task<GitLabGraphQLResponse<GitLabWorkItemTypesQueryData>> GetTypesAsync(
        string namespacePath,
        int? first = null,
        string? after = null,
        CancellationToken cancellationToken = default)
    {
        GitLabWorkItemTypesQueryVariables variables = new(namespacePath, first, after);

        return ExecuteWorkItemAsync(
            GraphQLWorkItemsDocuments.GetWorkItemTypesDocument,
            variables,
            GitLabGraphQLJsonContext.Default.GitLabWorkItemTypesQueryVariables,
            GitLabGraphQLJsonContext.Default.GitLabGraphQLResponseGitLabWorkItemTypesQueryData,
            "GetWorkItemTypes",
            cancellationToken);
    }

    public Task<GitLabGraphQLResponse<GitLabWorkItemTypesQueryData>> GetTypesAsync(
        string namespacePath,
        GitLabGraphQLCursorPage page,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(page);
        GitLabWorkItemTypesQueryVariables
            variables = new(namespacePath, page.First, page.After, page.Last, page.Before);

        return ExecuteWorkItemAsync(
            GraphQLWorkItemsDocuments.GetWorkItemTypesDocument,
            variables,
            GitLabGraphQLJsonContext.Default.GitLabWorkItemTypesQueryVariables,
            GitLabGraphQLJsonContext.Default.GitLabGraphQLResponseGitLabWorkItemTypesQueryData,
            "GetWorkItemTypes",
            cancellationToken);
    }

    public Task<GitLabGraphQLResponse<GitLabWorkItemByIdQueryData>> GetAsync(
        GitLabGraphQLGlobalId id,
        CancellationToken cancellationToken = default)
    {
        return GetAsync(id, GitLabWorkItemWidgetProfile.Core, cancellationToken);
    }

    public Task<GitLabGraphQLResponse<GitLabWorkItemByIdQueryData>> GetAsync(
        GitLabGraphQLGlobalId id,
        GitLabWorkItemWidgetProfile widgetProfile,
        CancellationToken cancellationToken = default)
    {
        GitLabWorkItemByIdQueryVariables variables = new(id);

        return ExecuteWorkItemAsync(
            GraphQLWorkItemsDocuments.GetWorkItemsQueryDocument(widgetProfile),
            variables,
            GitLabGraphQLJsonContext.Default.GitLabWorkItemByIdQueryVariables,
            GitLabGraphQLJsonContext.Default.GitLabGraphQLResponseGitLabWorkItemByIdQueryData,
            "GetWorkItemById",
            cancellationToken);
    }

    public Task<GitLabGraphQLResponse<GitLabWorkItemByLocatorQueryData>> GetAsync(
        GitLabWorkItemLocator locator,
        CancellationToken cancellationToken = default)
    {
        return GetAsync(locator, GitLabWorkItemWidgetProfile.Core, cancellationToken);
    }

    public Task<GitLabGraphQLResponse<GitLabWorkItemByLocatorQueryData>> GetAsync(
        GitLabWorkItemLocator locator,
        GitLabWorkItemWidgetProfile widgetProfile,
        CancellationToken cancellationToken = default)
    {
        GitLabWorkItemByLocatorQueryVariables variables = new(locator);

        return ExecuteWorkItemAsync(
            GraphQLWorkItemsDocuments.GetWorkItemsQueryDocument(widgetProfile),
            variables,
            GitLabGraphQLJsonContext.Default.GitLabWorkItemByLocatorQueryVariables,
            GitLabGraphQLJsonContext.Default.GitLabGraphQLResponseGitLabWorkItemByLocatorQueryData,
            "GetWorkItemByLocator",
            cancellationToken);
    }

    public Task<GitLabGraphQLResponse<GitLabWorkItemsQueryData>> ListAsync(
        string namespacePath,
        int? first = null,
        string? after = null,
        CancellationToken cancellationToken = default)
    {
        return ListAsync(namespacePath, first, after, GitLabWorkItemWidgetProfile.Core, cancellationToken);
    }

    public Task<GitLabGraphQLResponse<GitLabWorkItemsQueryData>> ListAsync(
        string namespacePath,
        int? first,
        string? after,
        GitLabWorkItemWidgetProfile widgetProfile,
        CancellationToken cancellationToken = default)
    {
        GitLabWorkItemsQueryVariables variables = new(namespacePath, first, after);

        return ExecuteWorkItemAsync(
            GraphQLWorkItemsDocuments.GetWorkItemsQueryDocument(widgetProfile),
            variables,
            GitLabGraphQLJsonContext.Default.GitLabWorkItemsQueryVariables,
            GitLabGraphQLJsonContext.Default.GitLabGraphQLResponseGitLabWorkItemsQueryData,
            "ListWorkItems",
            cancellationToken);
    }

    public Task<GitLabGraphQLResponse<GitLabWorkItemsQueryData>> ListAsync(
        string namespacePath,
        GitLabGraphQLCursorPage page,
        CancellationToken cancellationToken = default)
    {
        return ListAsync(namespacePath, page, GitLabWorkItemWidgetProfile.Core, cancellationToken);
    }

    public Task<GitLabGraphQLResponse<GitLabWorkItemsQueryData>> ListAsync(
        string namespacePath,
        GitLabGraphQLCursorPage page,
        GitLabWorkItemWidgetProfile widgetProfile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(page);
        GitLabWorkItemsQueryVariables variables = new(namespacePath, page.First, page.After, page.Last, page.Before);

        return ExecuteWorkItemAsync(
            GraphQLWorkItemsDocuments.GetWorkItemsQueryDocument(widgetProfile),
            variables,
            GitLabGraphQLJsonContext.Default.GitLabWorkItemsQueryVariables,
            GitLabGraphQLJsonContext.Default.GitLabGraphQLResponseGitLabWorkItemsQueryData,
            "ListWorkItems",
            cancellationToken);
    }

    public Task<GitLabGraphQLResponse<GitLabWorkItemCreateMutationData>> CreateAsync(
        GitLabWorkItemCreateInput input,
        CancellationToken cancellationToken = default)
    {
        GitLabWorkItemCreateMutationVariables variables = new(input);

        return ExecuteWorkItemAsync(
            GraphQLWorkItemsDocuments.CreateWorkItemDocument,
            variables,
            GitLabGraphQLJsonContext.Default.GitLabWorkItemCreateMutationVariables,
            GitLabGraphQLJsonContext.Default.GitLabGraphQLResponseGitLabWorkItemCreateMutationData,
            "CreateWorkItem",
            cancellationToken);
    }

    public Task<GitLabGraphQLResponse<GitLabWorkItemUpdateMutationData>> UpdateAsync(
        GitLabWorkItemUpdateInput input,
        CancellationToken cancellationToken = default)
    {
        GitLabWorkItemUpdateMutationVariables variables = new(input);

        return ExecuteWorkItemAsync(
            GraphQLWorkItemsDocuments.UpdateWorkItemDocument,
            variables,
            GitLabGraphQLJsonContext.Default.GitLabWorkItemUpdateMutationVariables,
            GitLabGraphQLJsonContext.Default.GitLabGraphQLResponseGitLabWorkItemUpdateMutationData,
            "UpdateWorkItem",
            cancellationToken);
    }

    public Task<GitLabGraphQLResponse<GitLabWorkItemDeleteMutationData>> DeleteAsync(
        GitLabWorkItemDeleteInput input,
        CancellationToken cancellationToken = default)
    {
        GitLabWorkItemDeleteMutationVariables variables = new(input);

        return ExecuteWorkItemAsync(
            GraphQLWorkItemsDocuments.DeleteWorkItemDocument,
            variables,
            GitLabGraphQLJsonContext.Default.GitLabWorkItemDeleteMutationVariables,
            GitLabGraphQLJsonContext.Default.GitLabGraphQLResponseGitLabWorkItemDeleteMutationData,
            "DeleteWorkItem",
            cancellationToken);
    }

    private Task<GitLabGraphQLResponse<TData>> ExecuteWorkItemAsync<TVariables, TData>(
        string document,
        TVariables variables,
        JsonTypeInfo<TVariables> variablesTypeInfo,
        JsonTypeInfo<GitLabGraphQLResponse<TData>> responseTypeInfo,
        string operationName,
        CancellationToken cancellationToken)
    {
        return graphQLClient.ExecuteAsync(
            document,
            variables,
            variablesTypeInfo,
            responseTypeInfo,
            operationName,
            cancellationToken);
    }
}