using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using GitLab.Client.Abstractions;
using GitLab.Client.Abstractions.Exceptions;
using GitLab.Client.Configuration;
using GitLab.Client.Endpoints;
using GitLab.Client.GraphQL.Protocol;
using GitLab.Client.Infrastructure.GraphQL;
using GitLab.Client.Infrastructure.Http;
using GitLab.Client.Tests.TestSupport;

using Microsoft.Extensions.Options;

namespace GitLab.Client.Tests.GraphQL.Client;

public sealed class GraphQLClientTests
{
    private const string ProjectDocument = """
                                           query Project($fullPath: ID!) {
                                             project(fullPath: $fullPath) {
                                               name
                                             }
                                           }
                                           """;

    private const string MultipartUploadDocument = """
                                                   mutation UploadWorkItems($fullPath: ID!, $file: Upload!) {
                                                     project(fullPath: $fullPath) {
                                                       name
                                                     }
                                                   }
                                                   """;

    private static readonly Uri RestBaseAddress = new("https://gitlab.example/api/v4/");

    private static JsonTypeInfo<GitLabGraphQLResponse<GraphQLClientTestData>> ResponseTypeInfo =>
        (JsonTypeInfo<GitLabGraphQLResponse<GraphQLClientTestData>>)GraphQLClientTestJsonContext.Default
            .GetTypeInfo(typeof(GitLabGraphQLResponse<GraphQLClientTestData>))!;

    [Fact]
    public async Task ExecuteAsync_PostsCamelCaseRequestToTheVersionlessGraphQLEndpoint()
    {
        string? requestBody = null;
        string? contentType = null;
        using StubHttpMessageHandler handler = new(request =>
        {
            requestBody = request.Content?.ReadAsStringAsync(TestContext.Current.CancellationToken)
                .GetAwaiter().GetResult();
            contentType = request.Content?.Headers.ContentType?.MediaType;

            return JsonResponse(HttpStatusCode.OK, """{ "data": { "project": { "name": "Client SDK" } } }""");
        });
        using HttpClient httpClient = new(handler) { BaseAddress = RestBaseAddress };
        GraphQLClient client = CreateClient(httpClient);

        GitLabGraphQLRequest request = CreateProjectRequest();
        GitLabGraphQLResponse<GraphQLClientTestData> response = await client.ExecuteAsync(
            request,
            ResponseTypeInfo,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpMethod.Post, handler.LastRequest?.Method);
        Assert.Equal("https://gitlab.example/api/graphql", handler.LastRequest?.RequestUri?.AbsoluteUri);
        Assert.Equal("application/json", contentType);

        string sentBody = Assert.IsType<string>(requestBody);
        using JsonDocument body = JsonDocument.Parse(sentBody);
        JsonElement root = body.RootElement;
        Assert.Equal(ProjectDocument, root.GetProperty("query").GetString());
        Assert.False(root.TryGetProperty("operationName", out _));
        Assert.Equal("group/client-sdk", root.GetProperty("variables").GetProperty("fullPath").GetString());
        Assert.False(root.GetProperty("variables").TryGetProperty("FullPath", out _));

        GraphQLClientTestProject project = Assert.IsType<GraphQLClientTestProject>(response.Data?.Project);
        Assert.Equal("Client SDK", project.Name);
    }

    [Fact]
    public async Task ExecuteAsync_LeavesPartialDataAndGraphQLErrorsTogetherInTheEnvelope()
    {
        const string responseJson = """
                                    {
                                      "data": { "project": { "name": "Client SDK" } },
                                      "errors": [
                                        {
                                          "message": "The confidential field is not available.",
                                          "path": [ "project", "confidential" ]
                                        }
                                      ]
                                    }
                                    """;
        using StubHttpMessageHandler handler = new(_ => JsonResponse(HttpStatusCode.OK, responseJson));
        using HttpClient httpClient = new(handler) { BaseAddress = RestBaseAddress };
        GraphQLClient client = CreateClient(httpClient);

        GitLabGraphQLResponse<GraphQLClientTestData> response = await client.ExecuteAsync(
            CreateProjectRequest(),
            ResponseTypeInfo,
            TestContext.Current.CancellationToken);

        // HTTP 200 is transport success. The caller needs both portions to decide whether partial data is useful.
        Assert.True(response.HasErrors);
        GraphQLClientTestProject project = Assert.IsType<GraphQLClientTestProject>(response.Data?.Project);
        Assert.Equal("Client SDK", project.Name);

        GitLabGraphQLError error = Assert.Single(response.Errors!);
        Assert.Equal("The confidential field is not available.", error.Message);
        JsonElement path = Assert.IsType<JsonElement>(error.Path);
        Assert.Equal(JsonValueKind.Array, path.ValueKind);
        Assert.Equal("project", path[0].GetString());
        Assert.Equal("confidential", path[1].GetString());
    }

    [Fact]
    public async Task ExecuteAsync_OnNonSuccessHttpResponse_UsesTheTypedTransportException()
    {
        using StubHttpMessageHandler handler = new(_ => JsonResponse(HttpStatusCode.Forbidden,
            """{ "message": "403 Forbidden" }"""));
        using HttpClient httpClient = new(handler) { BaseAddress = RestBaseAddress };
        GraphQLClient client = CreateClient(httpClient);

        GitLabForbiddenException exception = await Assert.ThrowsAsync<GitLabForbiddenException>(() =>
            client.ExecuteAsync(CreateProjectRequest(), ResponseTypeInfo, TestContext.Current.CancellationToken));

        Assert.Equal(HttpMethod.Post, exception.RequestMethod);
        Assert.Equal(new Uri("https://gitlab.example/api/graphql"), exception.RequestUri);
        Assert.Equal("403 Forbidden", exception.Message);
    }

    [Fact]
    public async Task ExecuteAsync_WithTypedConvenienceOverload_SerializesVariablesAndOperationName()
    {
        string? requestBody = null;
        using StubHttpMessageHandler handler = new(request =>
        {
            requestBody = request.Content?.ReadAsStringAsync(TestContext.Current.CancellationToken)
                .GetAwaiter().GetResult();
            return JsonResponse(HttpStatusCode.OK, """{ "data": { "project": { "name": "Client SDK" } } }""");
        });
        using HttpClient httpClient = new(handler) { BaseAddress = RestBaseAddress };
        GraphQLClient client = CreateClient(httpClient);

        GitLabGraphQLResponse<GraphQLClientTestData> response = await client.ExecuteAsync(
            ProjectDocument,
            new GraphQLClientTestVariables { FullPath = "group/client-sdk" },
            GraphQLClientTestJsonContext.Default.GraphQLClientTestVariables,
            ResponseTypeInfo,
            "Project",
            TestContext.Current.CancellationToken);

        using JsonDocument body = JsonDocument.Parse(Assert.IsType<string>(requestBody));
        Assert.Equal("Project", body.RootElement.GetProperty("operationName").GetString());
        Assert.Equal("group/client-sdk", body.RootElement.GetProperty("variables").GetProperty("fullPath").GetString());
        Assert.Equal("Client SDK", response.Data?.Project?.Name);
    }

    [Fact]
    public async Task ExecuteAsync_RejectedSubscriptionDocument_ThrowsNotSupportedExceptionBeforeSending()
    {
        using StubHttpMessageHandler handler = new(_ =>
            throw new InvalidOperationException("Subscription requests must not reach HTTP."));
        using HttpClient httpClient = new(handler) { BaseAddress = RestBaseAddress };
        GraphQLClient client = CreateClient(httpClient);

        NotSupportedException exception = await Assert.ThrowsAsync<NotSupportedException>(() =>
            client.ExecuteAsync(
                "subscription WorkItemUpdates { workItemUpdated { id } }",
                ResponseTypeInfo,
                cancellationToken: TestContext.Current.CancellationToken));

        Assert.Contains("/-/cable", exception.Message, StringComparison.Ordinal);
        Assert.Null(handler.LastRequest);
    }

    [Fact]
    public async Task ExecuteAsync_WithHttp401_UsesAuthenticationException()
    {
        using StubHttpMessageHandler handler = new(_ => JsonResponse(HttpStatusCode.Unauthorized,
            """{ "message": "401 Unauthorized" }"""));
        using HttpClient httpClient = new(handler) { BaseAddress = RestBaseAddress };
        GraphQLClient client = CreateClient(httpClient);

        GitLabAuthenticationException exception = await Assert.ThrowsAsync<GitLabAuthenticationException>(() =>
            client.ExecuteAsync(CreateProjectRequest(), ResponseTypeInfo, TestContext.Current.CancellationToken));

        Assert.Equal(HttpMethod.Post, exception.RequestMethod);
        Assert.Equal(new Uri("https://gitlab.example/api/graphql"), exception.RequestUri);
    }

    [Fact]
    public async Task ExecuteAsync_WithGraphQLValidationError_PreservesErrorsAndNullData()
    {
        const string responseJson = """
                                    {
                                      "data": null,
                                      "errors": [
                                        {
                                          "message": "Field 'workItemz' doesn't exist on type 'Query'.",
                                          "locations": [{ "line": 2, "column": 3 }],
                                          "extensions": { "code": "undefinedField" }
                                        }
                                      ]
                                    }
                                    """;
        using StubHttpMessageHandler handler = new(_ => JsonResponse(HttpStatusCode.OK, responseJson));
        using HttpClient httpClient = new(handler) { BaseAddress = RestBaseAddress };
        GraphQLClient client = CreateClient(httpClient);

        GitLabGraphQLResponse<GraphQLClientTestData> response = await client.ExecuteAsync(
            CreateProjectRequest(),
            ResponseTypeInfo,
            TestContext.Current.CancellationToken);

        Assert.Null(response.Data);
        GitLabGraphQLError error = Assert.Single(response.Errors!);
        Assert.Equal("Field 'workItemz' doesn't exist on type 'Query'.", error.Message);
        Assert.Equal(2, Assert.Single(error.Locations!).Line);
        Assert.Equal("undefinedField", error.Extensions?.GetProperty("code").GetString());
    }

    [Fact]
    public async Task ExecuteMultipartAsync_PostsOperationsMapAndFileParts()
    {
        string? operations = null;
        string? map = null;
        string? fileName = null;
        string? uploadedContent = null;
        using StubHttpMessageHandler handler = new(request =>
        {
            string contentType = request.Content?.Headers.ContentType?.MediaType ?? "";
            Assert.StartsWith("multipart/form-data", contentType, StringComparison.Ordinal);

            MultipartFormDataContent multipart =
                Assert.IsType<MultipartFormDataContent>(request.Content);
            foreach (HttpContent part in multipart)
            {
                string? name = part.Headers.ContentDisposition?.Name?.Trim('"');
                if (name == "operations")
                {
                    operations = part.ReadAsStringAsync(TestContext.Current.CancellationToken)
                        .GetAwaiter().GetResult();
                }
                else if (name == "map")
                {
                    map = part.ReadAsStringAsync(TestContext.Current.CancellationToken)
                        .GetAwaiter().GetResult();
                }
                else if (name == "0")
                {
                    fileName = part.Headers.ContentDisposition?.FileName?.Trim('"');
                    uploadedContent = part.ReadAsStringAsync(TestContext.Current.CancellationToken)
                        .GetAwaiter().GetResult();
                }
            }

            return JsonResponse(HttpStatusCode.OK,
                """{ "data": { "project": { "name": "Uploaded" } } }""");
        });
        using HttpClient httpClient = new(handler) { BaseAddress = RestBaseAddress };
        GraphQLClient client = CreateClient(httpClient);
        using MemoryStream upload = new(Encoding.UTF8.GetBytes("work item"));

        GitLabGraphQLResponse<GraphQLClientTestData> response = await client.ExecuteMultipartAsync(
            CreateUploadRequest(),
            new GitLabFileUpload
            {
                Content = upload,
                FileName = "work-items.csv",
                ContentType = "text/csv"
            },
            ["variables.file"],
            ResponseTypeInfo,
            TestContext.Current.CancellationToken);

        Assert.Equal("work-items.csv", fileName);
        Assert.Equal("work item", uploadedContent);
        Assert.NotNull(operations);
        Assert.NotNull(map);
        using JsonDocument operationsDocument = JsonDocument.Parse(operations);
        Assert.Equal(MultipartUploadDocument, operationsDocument.RootElement.GetProperty("query").GetString());
        JsonElement variables = operationsDocument.RootElement.GetProperty("variables");
        Assert.Equal("group/client-sdk", variables.GetProperty("fullPath").GetString());
        Assert.Equal(JsonValueKind.Null, variables.GetProperty("file").ValueKind);
        using JsonDocument mapDocument = JsonDocument.Parse(map);
        Assert.Equal("variables.file",
            mapDocument.RootElement.GetProperty("0")[0].GetString());
        Assert.Equal("Uploaded", response.Data?.Project?.Name);
    }

    [Fact]
    public async Task ExecuteAsync_RejectsANullDirectlyInstantiatedQueryBeforeSending()
    {
        using StubHttpMessageHandler handler = new(_ =>
            throw new InvalidOperationException("An invalid GraphQL request must not reach the HTTP pipeline."));
        using HttpClient httpClient = new(handler) { BaseAddress = RestBaseAddress };
        GraphQLClient client = CreateClient(httpClient);
        GitLabGraphQLRequest request = new() { Query = null! };

        ArgumentNullException exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
            await client.ExecuteAsync(request, ResponseTypeInfo, TestContext.Current.CancellationToken)
                .ConfigureAwait(false));

        Assert.Equal("Query", exception.ParamName);
        Assert.Null(handler.LastRequest);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \t\r\n ")]
    public async Task ExecuteAsync_RejectsAnEmptyOrWhitespaceDirectlyInstantiatedQueryBeforeSending(string query)
    {
        using StubHttpMessageHandler handler = new(_ =>
            throw new InvalidOperationException("An invalid GraphQL request must not reach the HTTP pipeline."));
        using HttpClient httpClient = new(handler) { BaseAddress = RestBaseAddress };
        GraphQLClient client = CreateClient(httpClient);
        GitLabGraphQLRequest request = new() { Query = query };

        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(async () =>
            await client.ExecuteAsync(request, ResponseTypeInfo, TestContext.Current.CancellationToken)
                .ConfigureAwait(false));

        Assert.Equal("Query", exception.ParamName);
        Assert.Null(handler.LastRequest);
    }

    private static GraphQLClient CreateClient(HttpClient httpClient)
    {
        IGitLabApiConnection restConnection = new GitLabApiConnection(httpClient);
        IOptionsMonitor<GitLabClientOptions> options = new FixedOptionsMonitor<GitLabClientOptions>(
            new GitLabClientOptions { AccessToken = "glpat-test-token", BaseAddress = RestBaseAddress });
        IGitLabGraphQLConnection graphQLConnection = new GitLabGraphQLConnection(restConnection, options);

        return new GraphQLClient(graphQLConnection);
    }

    private static GitLabGraphQLRequest CreateProjectRequest()
    {
        return GitLabGraphQLRequest.Create(
            ProjectDocument,
            new GraphQLClientTestVariables { FullPath = "group/client-sdk" },
            GraphQLClientTestJsonContext.Default.GraphQLClientTestVariables);
    }

    private static GitLabGraphQLRequest CreateUploadRequest()
    {
        return GitLabGraphQLRequest.Create(
            MultipartUploadDocument,
            new GraphQLClientMultipartTestVariables { FullPath = "group/client-sdk", File = "placeholder" },
            GraphQLClientTestJsonContext.Default.GraphQLClientMultipartTestVariables);
    }

    private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string content)
    {
        return new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(content, Encoding.UTF8, "application/json")
        };
    }

    private sealed class FixedOptionsMonitor<TOptions>(TOptions currentValue) : IOptionsMonitor<TOptions>
        where TOptions : class
    {
        public TOptions CurrentValue => currentValue;

        public TOptions Get(string? name)
        {
            return currentValue;
        }

        public IDisposable OnChange(Action<TOptions, string?> listener)
        {
            return NoOpDisposable.Instance;
        }

        private sealed class NoOpDisposable : IDisposable
        {
            public static NoOpDisposable Instance { get; } = new();

            public void Dispose()
            {
            }
        }
    }
}