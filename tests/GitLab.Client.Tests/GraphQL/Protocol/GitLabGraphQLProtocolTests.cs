namespace GitLab.Client.Tests.GraphQL.Protocol;

/// <summary>
///     Pins the GraphQL wire envelope independently from the REST snake_case context. GraphQL variables and the
///     envelope itself must remain source-generated and camelCase so native-AOT callers can supply arbitrary typed
///     operation variables without a reflection serialization fallback.
/// </summary>
public sealed class GitLabGraphQlProtocolTests
{
    [Fact]
    public void Create_SerializesCamelCaseVariablesAndOperationNameThroughSourceGeneratedContexts()
    {
        GitLabGraphQlRequest request = GitLabGraphQlRequest.Create(
            "query GetWorkItem($namespaceFullPath: ID!, $workItemIid: String!) { workItem { id } }",
            CreateVariables(),
            GraphQlProtocolTestJsonContext.Default.GraphQlProtocolVariables,
            "GetWorkItem");

        string json = JsonSerializer.Serialize(request, GitLabGraphQLJsonContext.Default.GitLabGraphQlRequest);

        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement envelope = document.RootElement;
        JsonElement variables = envelope.GetProperty("variables");

        Assert.Equal(
            "query GetWorkItem($namespaceFullPath: ID!, $workItemIid: String!) { workItem { id } }",
            envelope.GetProperty("query").GetString());
        Assert.Equal("GetWorkItem", envelope.GetProperty("operationName").GetString());
        Assert.Equal("group/project", variables.GetProperty("namespaceFullPath").GetString());
        Assert.Equal("42", variables.GetProperty("workItemIid").GetString());
        Assert.False(variables.TryGetProperty("namespace_full_path", out _));
        Assert.False(envelope.TryGetProperty("operation_name", out _));
    }

    [Fact]
    public void Create_NormalizesWhitespaceOperationNameAndOmitsItFromTheWireEnvelope()
    {
        GitLabGraphQlRequest request = GitLabGraphQlRequest.Create(
            "query { currentUser { id } }",
            CreateVariables(),
            GraphQlProtocolTestJsonContext.Default.GraphQlProtocolVariables,
            " \t\r\n ");

        string json = JsonSerializer.Serialize(request, GitLabGraphQLJsonContext.Default.GitLabGraphQlRequest);

        using JsonDocument document = JsonDocument.Parse(json);

        Assert.Null(request.OperationName);
        Assert.False(document.RootElement.TryGetProperty("operationName", out _));
    }

    [Fact]
    public void QueryAndMutation_FactoryMethods_CreateNormalizedEnvelopesWithoutVariables()
    {
        GitLabGraphQlRequest query = GitLabGraphQlRequest.CreateQuery("query { currentUser { id } }", "CurrentUser");
        GitLabGraphQlRequest mutation = GitLabGraphQlRequest.CreateMutation(
            "mutation { workItemDelete(input: { id: \"gid://gitlab/WorkItem/1\" }) { errors } }");

        Assert.Equal("query { currentUser { id } }", query.Query);
        Assert.Equal("CurrentUser", query.OperationName);
        Assert.Null(query.Variables);
        Assert.Equal("mutation { workItemDelete(input: { id: \"gid://gitlab/WorkItem/1\" }) { errors } }",
            mutation.Query);
        Assert.Null(mutation.OperationName);
        Assert.Null(mutation.Variables);
    }

    [Fact]
    public void WithVariablesAndWithOperationName_CopyAndNormalizeTheRequest()
    {
        GitLabGraphQlRequest request = GitLabGraphQlRequest.CreateQuery(
                "query GetWorkItem($namespaceFullPath: ID!, $workItemIid: String!) { workItem { id } }")
            .WithVariables(CreateVariables(), GraphQlProtocolTestJsonContext.Default.GraphQlProtocolVariables)
            .WithOperationName("GetWorkItem");

        string json = JsonSerializer.Serialize(request, GitLabGraphQLJsonContext.Default.GitLabGraphQlRequest);
        using JsonDocument document = JsonDocument.Parse(json);

        Assert.Equal("GetWorkItem", request.OperationName);
        Assert.Equal("group/project",
            document.RootElement.GetProperty("variables").GetProperty("namespaceFullPath").GetString());
    }

    [Fact]
    public void Create_RejectsANullQuery()
    {
        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() =>
            GitLabGraphQlRequest.Create(
                null!,
                CreateVariables(),
                GraphQlProtocolTestJsonContext.Default.GraphQlProtocolVariables));

        Assert.Equal("query", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \t\r\n ")]
    public void Create_RejectsAnEmptyOrWhitespaceQuery(string query)
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() =>
            GitLabGraphQlRequest.Create(
                query,
                CreateVariables(),
                GraphQlProtocolTestJsonContext.Default.GraphQlProtocolVariables));

        Assert.Equal("query", exception.ParamName);
    }

    [Fact]
    public void Create_RejectsNullSourceGeneratedVariablesMetadata()
    {
        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() =>
            GitLabGraphQlRequest.Create(
                "query { currentUser { id } }",
                CreateVariables(),
                null!));

        Assert.Equal("variablesTypeInfo", exception.ParamName);
    }

    [Fact]
    public void Response_DeserializesPartialDataAndErrorsTogetherThroughSourceGeneratedMetadata()
    {
        const string json =
            """
            {
              "data": { "title": "Visible work item" },
              "errors": [
                {
                  "message": "The description widget is not available.",
                  "locations": [{ "line": 4, "column": 9 }],
                  "path": ["workItem", "descriptionWidget"],
                  "extensions": { "code": "RESOURCE_NOT_AVAILABLE" }
                }
              ],
              "extensions": { "requestId": "graphql-request-19" }
            }
            """;

        JsonTypeInfo<GitLabGraphQlResponse<GraphQlProtocolResponseData>> typeInfo =
            GetResponseTypeInfo();
        GitLabGraphQlResponse<GraphQlProtocolResponseData> response =
            JsonSerializer.Deserialize(json, typeInfo)
            ?? throw new InvalidOperationException(
                "The source-generated GraphQL response metadata should deserialize.");

        GitLabGraphQlError error = Assert.Single(response.Errors!);
        GitLabGraphQlErrorLocation location = Assert.Single(error.Locations!);

        Assert.Equal("Visible work item", response.Data?.Title);
        Assert.True(response.HasErrors);
        Assert.Equal("The description widget is not available.", error.Message);
        Assert.Equal(4, location.Line);
        Assert.Equal(9, location.Column);
        Assert.True(error.Path.HasValue);
        Assert.Equal("workItem", error.Path.Value[0].GetString());
        Assert.Equal("descriptionWidget", error.Path.Value[1].GetString());
        Assert.True(error.Extensions.HasValue);
        Assert.Equal("RESOURCE_NOT_AVAILABLE", error.Extensions.Value.GetProperty("code").GetString());
        Assert.True(response.Extensions.HasValue);
        Assert.Equal("graphql-request-19", response.Extensions.Value.GetProperty("requestId").GetString());
    }

    [Fact]
    public void Response_HasErrorsIsFalseWhenErrorsAreAbsentOrEmpty()
    {
        GitLabGraphQlResponse<GraphQlProtocolResponseData> absent = new()
        {
            Data = new GraphQlProtocolResponseData { Title = "Visible work item" }
        };
        GitLabGraphQlResponse<GraphQlProtocolResponseData> empty = new() { Errors = [] };

        Assert.False(absent.HasErrors);
        Assert.False(empty.HasErrors);
    }

    private static GraphQlProtocolVariables CreateVariables()
    {
        return new GraphQlProtocolVariables { NamespaceFullPath = "group/project", WorkItemIid = "42" };
    }

    private static JsonTypeInfo<GitLabGraphQlResponse<GraphQlProtocolResponseData>> GetResponseTypeInfo()
    {
        return (JsonTypeInfo<GitLabGraphQlResponse<GraphQlProtocolResponseData>>)
            (GraphQlProtocolTestJsonContext.Default.GetTypeInfo(
                 typeof(GitLabGraphQlResponse<GraphQlProtocolResponseData>))
             ?? throw new InvalidOperationException("The test response envelope must have generated JSON metadata."));
    }
}