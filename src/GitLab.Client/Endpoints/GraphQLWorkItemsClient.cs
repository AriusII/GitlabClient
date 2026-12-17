namespace GitLab.Client.Endpoints;

internal sealed class GraphQlWorkItemsClient(IGraphQlClient graphQlClient) : IGraphQlWorkItemsClient
{
    public Task<GitLabGraphQlResponse<GitLabWorkItemTypesQueryData>> GetTypesAsync(
        string namespacePath,
        int? first = null,
        string? after = null,
        CancellationToken cancellationToken = default)
    {
        GitLabWorkItemTypesQueryVariables variables = new(namespacePath, first, after);
        return ExecuteNamespaceFallbackAsync(
            GraphQlWorkItemsDocuments.GetWorkItemTypesDocument.Replace(
                "namespace: group(fullPath: $fullPath)",
                "namespace: project(fullPath: $fullPath)",
                StringComparison.Ordinal),
            GraphQlWorkItemsDocuments.GetWorkItemTypesDocument,
            variables,
            GitLabGraphQLJsonContext.Default.GitLabWorkItemTypesQueryVariables,
            GitLabGraphQLJsonContext.Default.GitLabGraphQlResponseGitLabWorkItemTypesQueryData,
            "GetWorkItemTypes",
            data => data.Namespace,
            cancellationToken);
    }

    public Task<GitLabGraphQlResponse<GitLabWorkItemTypesQueryData>> GetTypesAsync(
        string namespacePath,
        GitLabGraphQlCursorPage page,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(page);
        GitLabWorkItemTypesQueryVariables
            variables = new(namespacePath, page.First, page.After, page.Last, page.Before);

        return ExecuteNamespaceFallbackAsync(
            GraphQlWorkItemsDocuments.GetWorkItemTypesDocument.Replace(
                "namespace: group(fullPath: $fullPath)",
                "namespace: project(fullPath: $fullPath)",
                StringComparison.Ordinal),
            GraphQlWorkItemsDocuments.GetWorkItemTypesDocument,
            variables,
            GitLabGraphQLJsonContext.Default.GitLabWorkItemTypesQueryVariables,
            GitLabGraphQLJsonContext.Default.GitLabGraphQlResponseGitLabWorkItemTypesQueryData,
            "GetWorkItemTypes",
            data => data.Namespace,
            cancellationToken);
    }

    public Task<GitLabGraphQlResponse<GitLabWorkItemByIdQueryData>> GetAsync(
        GitLabGraphQlGlobalId id,
        CancellationToken cancellationToken = default)
    {
        return GetAsync(id, GitLabWorkItemWidgetProfile.Core, cancellationToken);
    }

    public Task<GitLabGraphQlResponse<GitLabWorkItemByIdQueryData>> GetAsync(
        GitLabGraphQlGlobalId id,
        GitLabWorkItemWidgetProfile widgetProfile,
        CancellationToken cancellationToken = default)
    {
        GitLabWorkItemByIdQueryVariables variables = new(id);

        return ExecuteWorkItemAsync(
            GraphQlWorkItemsDocuments.GetWorkItemsQueryDocument(widgetProfile),
            variables,
            GitLabGraphQLJsonContext.Default.GitLabWorkItemByIdQueryVariables,
            GitLabGraphQLJsonContext.Default.GitLabGraphQlResponseGitLabWorkItemByIdQueryData,
            "GetWorkItemById",
            cancellationToken);
    }

    public Task<GitLabGraphQlResponse<GitLabWorkItemByLocatorQueryData>> GetAsync(
        GitLabWorkItemLocator locator,
        CancellationToken cancellationToken = default)
    {
        return GetAsync(locator, GitLabWorkItemWidgetProfile.Core, cancellationToken);
    }

    public Task<GitLabGraphQlResponse<GitLabWorkItemByLocatorQueryData>> GetAsync(
        GitLabWorkItemLocator locator,
        GitLabWorkItemWidgetProfile widgetProfile,
        CancellationToken cancellationToken = default)
    {
        GitLabWorkItemByLocatorQueryVariables variables = new(locator);
        string groupDocument = GraphQlWorkItemsDocuments.GetWorkItemsQueryDocument(widgetProfile);
        return ExecuteNamespaceFallbackAsync(
            groupDocument.Replace(
                "namespace: group(fullPath: $fullPath)",
                "namespace: project(fullPath: $fullPath)",
                StringComparison.Ordinal),
            groupDocument,
            variables,
            GitLabGraphQLJsonContext.Default.GitLabWorkItemByLocatorQueryVariables,
            GitLabGraphQLJsonContext.Default.GitLabGraphQlResponseGitLabWorkItemByLocatorQueryData,
            "GetWorkItemByLocator",
            data => data.Namespace,
            cancellationToken);
    }

    public Task<GitLabGraphQlResponse<GitLabWorkItemsQueryData>> ListAsync(
        string namespacePath,
        int? first = null,
        string? after = null,
        CancellationToken cancellationToken = default)
    {
        return ListAsync(namespacePath, first, after, GitLabWorkItemWidgetProfile.Core, cancellationToken);
    }

    public Task<GitLabGraphQlResponse<GitLabWorkItemsQueryData>> ListAsync(
        string namespacePath,
        int? first,
        string? after,
        GitLabWorkItemWidgetProfile widgetProfile,
        CancellationToken cancellationToken = default)
    {
        GitLabWorkItemsQueryVariables variables = new(namespacePath, first, after);

        string groupDocument = GraphQlWorkItemsDocuments.GetWorkItemsQueryDocument(widgetProfile);
        return ExecuteNamespaceFallbackAsync(
            groupDocument.Replace(
                "namespace: group(fullPath: $fullPath)",
                "namespace: project(fullPath: $fullPath)",
                StringComparison.Ordinal),
            groupDocument,
            variables,
            GitLabGraphQLJsonContext.Default.GitLabWorkItemsQueryVariables,
            GitLabGraphQLJsonContext.Default.GitLabGraphQlResponseGitLabWorkItemsQueryData,
            "ListWorkItems",
            data => data.Namespace,
            cancellationToken);
    }

    public Task<GitLabGraphQlResponse<GitLabWorkItemsQueryData>> ListAsync(
        string namespacePath,
        GitLabGraphQlCursorPage page,
        CancellationToken cancellationToken = default)
    {
        return ListAsync(namespacePath, page, GitLabWorkItemWidgetProfile.Core, cancellationToken);
    }

    public Task<GitLabGraphQlResponse<GitLabWorkItemsQueryData>> ListAsync(
        string namespacePath,
        GitLabGraphQlCursorPage page,
        GitLabWorkItemWidgetProfile widgetProfile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(page);
        GitLabWorkItemsQueryVariables variables = new(namespacePath, page.First, page.After, page.Last, page.Before);

        string groupDocument = GraphQlWorkItemsDocuments.GetWorkItemsQueryDocument(widgetProfile);
        return ExecuteNamespaceFallbackAsync(
            groupDocument.Replace(
                "namespace: group(fullPath: $fullPath)",
                "namespace: project(fullPath: $fullPath)",
                StringComparison.Ordinal),
            groupDocument,
            variables,
            GitLabGraphQLJsonContext.Default.GitLabWorkItemsQueryVariables,
            GitLabGraphQLJsonContext.Default.GitLabGraphQlResponseGitLabWorkItemsQueryData,
            "ListWorkItems",
            data => data.Namespace,
            cancellationToken);
    }

    public Task<GitLabGraphQlResponse<GitLabWorkItemCreateMutationData>> CreateAsync(
        GitLabWorkItemCreateInput input,
        CancellationToken cancellationToken = default)
    {
        GitLabWorkItemCreateMutationVariables variables = new(input);

        return ExecuteWorkItemAsync(
            GraphQlWorkItemsDocuments.CreateWorkItemDocument,
            variables,
            GitLabGraphQLJsonContext.Default.GitLabWorkItemCreateMutationVariables,
            GitLabGraphQLJsonContext.Default.GitLabGraphQlResponseGitLabWorkItemCreateMutationData,
            "CreateWorkItem",
            cancellationToken);
    }

    public Task<GitLabGraphQlResponse<GitLabWorkItemUpdateMutationData>> UpdateAsync(
        GitLabWorkItemUpdateInput input,
        CancellationToken cancellationToken = default)
    {
        GitLabWorkItemUpdateMutationVariables variables = new(input);

        return ExecuteWorkItemAsync(
            GraphQlWorkItemsDocuments.UpdateWorkItemDocument,
            variables,
            GitLabGraphQLJsonContext.Default.GitLabWorkItemUpdateMutationVariables,
            GitLabGraphQLJsonContext.Default.GitLabGraphQlResponseGitLabWorkItemUpdateMutationData,
            "UpdateWorkItem",
            cancellationToken);
    }

    public Task<GitLabGraphQlResponse<GitLabWorkItemDeleteMutationData>> DeleteAsync(
        GitLabWorkItemDeleteInput input,
        CancellationToken cancellationToken = default)
    {
        GitLabWorkItemDeleteMutationVariables variables = new(input);

        return ExecuteWorkItemAsync(
            GraphQlWorkItemsDocuments.DeleteWorkItemDocument,
            variables,
            GitLabGraphQLJsonContext.Default.GitLabWorkItemDeleteMutationVariables,
            GitLabGraphQLJsonContext.Default.GitLabGraphQlResponseGitLabWorkItemDeleteMutationData,
            "DeleteWorkItem",
            cancellationToken);
    }

    private async Task<GitLabGraphQlResponse<TData>> ExecuteNamespaceFallbackAsync<TVariables, TData>(
        string projectDocument,
        string groupDocument,
        TVariables variables,
        JsonTypeInfo<TVariables> variablesTypeInfo,
        JsonTypeInfo<GitLabGraphQlResponse<TData>> responseTypeInfo,
        string operationName,
        Func<TData, GitLabWorkItemNamespace?> namespaceSelector,
        CancellationToken cancellationToken)
    {
        GitLabGraphQlResponse<TData> projectResponse = await graphQlClient.ExecuteAsync(
            projectDocument,
            variables,
            variablesTypeInfo,
            responseTypeInfo,
            operationName,
            cancellationToken).ConfigureAwait(false);
        if (projectResponse.Data is { } projectData && namespaceSelector(projectData) is not null)
        {
            return projectResponse;
        }

        return await graphQlClient.ExecuteAsync(
            groupDocument,
            variables,
            variablesTypeInfo,
            responseTypeInfo,
            operationName,
            cancellationToken).ConfigureAwait(false);
    }

    private Task<GitLabGraphQlResponse<TData>> ExecuteWorkItemAsync<TVariables, TData>(
        string document,
        TVariables variables,
        JsonTypeInfo<TVariables> variablesTypeInfo,
        JsonTypeInfo<GitLabGraphQlResponse<TData>> responseTypeInfo,
        string operationName,
        CancellationToken cancellationToken)
    {
        return graphQlClient.ExecuteAsync(
            document,
            variables,
            variablesTypeInfo,
            responseTypeInfo,
            operationName,
            cancellationToken);
    }
}