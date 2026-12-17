// Native AOT smoke test: exercises DI registration, retry/auth/rate-limit handler wiring, REST
// and GraphQL source-generated JSON paths, and optional live API access. Publish with
// `dotnet publish -c Release -r <rid> -p:PublishAot=true` and treat any trim/AOT warning from
// this project or GitLab.Client as a build break.

using System.Net;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

using GitLab.Client.Abstractions;
using GitLab.Client.Abstractions.Exceptions;
using GitLab.Client.Batching;
using GitLab.Client.Configuration;
using GitLab.Client.GraphQL.Protocol;
using GitLab.Client.Infrastructure.RateLimiting;
using GitLab.Client.Models;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

IConfiguration configuration = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", true)
    .AddEnvironmentVariables()
    .Build();

ServiceCollection services = new();
ProbePrimaryHandler.ResetCounters();

services.AddGitLabClient(configuration)
    .ConfigurePrimaryHttpMessageHandler(static () => new ProbePrimaryHandler());

// appsettings.json ships with an empty AccessToken so the file can be committed; fall back to
// GITLAB_TOKEN (and finally a placeholder) whenever the bound configuration didn't supply one.
services.PostConfigure<GitLabClientOptions>(options =>
{
    if (string.IsNullOrEmpty(options.AccessToken))
    {
        options.AccessToken = Environment.GetEnvironmentVariable("GITLAB_TOKEN") ?? "glpat-example-token";
    }
});

await using ServiceProvider provider = services.BuildServiceProvider();

IGitLabClient gitLab = provider.GetRequiredService<IGitLabClient>();
IGitLabApiConnection connection = provider.GetRequiredService<IGitLabApiConnection>();
IGitLabRateLimitTracker rateLimit = provider.GetRequiredService<IGitLabRateLimitTracker>();

RestProbePayload restProbe = await connection.GetAsync(
    new Uri("projects/1", UriKind.Relative),
    HarnessJsonContext.Default.RestProbePayload,
    CancellationToken.None);
Console.WriteLine($"REST JSON probe returned '{restProbe.Value}' after {ProbePrimaryHandler.RestAttemptCount} attempts.");

// Resolve the GraphQL root and its curated Work Items entry point and exercise the generic
// JsonTypeInfo<T> executor path with a custom payload contract.
IGraphQLClient graphQL = gitLab.GraphQL;
ArgumentNullException.ThrowIfNull(graphQL.WorkItems);
GitLabGraphQLRequest graphQLRequest = GitLabGraphQLRequest.Create(
    "query Probe($fullPath: ID!) { project(fullPath: $fullPath) { name } }",
    new GraphQLProbeVariables { FullPath = "group/probe" },
    HarnessJsonContext.Default.GraphQLProbeVariables);
JsonTypeInfo<GitLabGraphQLResponse<GraphQLProbeData>> graphQLResponseType =
    (JsonTypeInfo<GitLabGraphQLResponse<GraphQLProbeData>>)(
        HarnessJsonContext.Default.GetTypeInfo(typeof(GitLabGraphQLResponse<GraphQLProbeData>))
        ?? throw new InvalidOperationException("Missing GraphQL response JsonTypeInfo<T>."));

GitLabGraphQLResponse<GraphQLProbeData> graphQLProbe = await graphQL.ExecuteAsync(
    graphQLRequest,
    graphQLResponseType,
    CancellationToken.None);
Console.WriteLine($"GraphQL JsonTypeInfo<T> probe returned '{graphQLProbe.Data?.Project?.Name}'.");

// Exercise the client-side batch facade through the generated root client without creating network traffic. This
// keeps its generic contracts and generated DI wiring in the Native AOT reachability graph.
GitLabBatchExecution emptyBatch = await gitLab.Batches.Create().ExecuteAsync();
Console.WriteLine($"GitLab batch client resolved with {emptyBatch.Count} queued operations.");

if (rateLimit.Current is null || rateLimit.Current.Value.Remaining is null)
{
    throw new InvalidOperationException("Rate-limit tracker did not observe probe responses.");
}

Console.WriteLine(
    $"Rate-limit tracker observed latest remaining value: {rateLimit.Current.Value.Remaining.Value}.");
Console.WriteLine("Validated retry/auth/rate-limit wiring through offline transport probes.");

if (string.Equals(Environment.GetEnvironmentVariable("GITLAB_AOT_LIVE"), "1", StringComparison.Ordinal))
{
    try
    {
        GitLabProject project = await gitLab.Projects.GetAsync("gitlab-org/gitlab");
        Console.WriteLine($"{project.PathWithNamespace} ({project.Visibility}): {project.WebUrl}");
    }
    catch (GitLabAuthenticationException ex)
    {
        Console.WriteLine($"GitLab rejected the token: {ex.Message}");
    }
    catch (GitLabNotFoundException ex)
    {
        Console.WriteLine($"Project not found or not visible to this token: {ex.Message}");
    }
    catch (GitLabRateLimitExceededException ex)
    {
        Console.WriteLine($"GitLab throttled the request; retry after {ex.RetryAfter}.");
    }
    catch (GitLabValidationException ex)
    {
        Console.WriteLine($"GitLab rejected the request ({ex.Errors.Count} field errors): {ex.Message}");
    }
    catch (GitLabServerException ex)
    {
        Console.WriteLine($"GitLab failed to handle the request (transient: {ex.IsTransient}): {ex.Message}");
    }
    catch (GitLabApiException ex)
    {
        Console.WriteLine($"GitLab API call failed ({(int)ex.StatusCode} {ex.StatusCode}): {ex.Message}");
    }
}
else
{
    Console.WriteLine("Skipping live GitLab API probe (set GITLAB_AOT_LIVE=1 to enable).");
}

internal sealed class ProbePrimaryHandler : HttpMessageHandler
{
    private static int _restAttemptCount;

    public static int RestAttemptCount => Volatile.Read(ref _restAttemptCount);

    public static void ResetCounters()
    {
        Interlocked.Exchange(ref _restAttemptCount, 0);
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Headers.Contains("PRIVATE-TOKEN") is false
            && request.Headers.Authorization is null
            && request.Headers.Contains("JOB-TOKEN") is false)
        {
            throw new InvalidOperationException("Authentication handler did not stamp credentials.");
        }

        string path = request.RequestUri?.AbsolutePath ?? string.Empty;
        if (request.Method == HttpMethod.Get && path.Contains("/projects/", StringComparison.Ordinal))
        {
            int attempt = Interlocked.Increment(ref _restAttemptCount);
            if (attempt == 1)
            {
                HttpResponseMessage transient = new(HttpStatusCode.ServiceUnavailable)
                {
                    Content = new StringContent("""{ "message": "retry" }""", Encoding.UTF8, "application/json"),
                    RequestMessage = request
                };
                transient.Headers.TryAddWithoutValidation("Retry-After", "0");
                transient.Headers.TryAddWithoutValidation("RateLimit-Limit", "600");
                transient.Headers.TryAddWithoutValidation("RateLimit-Remaining", "7");
                return Task.FromResult(transient);
            }

            HttpResponseMessage success = new(HttpStatusCode.OK)
            {
                Content = new StringContent("""{ "value": "ok" }""", Encoding.UTF8, "application/json"),
                RequestMessage = request
            };
            success.Headers.TryAddWithoutValidation("RateLimit-Limit", "600");
            success.Headers.TryAddWithoutValidation("RateLimit-Remaining", "6");
            return Task.FromResult(success);
        }

        if (request.Method == HttpMethod.Post && path.EndsWith("/api/graphql", StringComparison.Ordinal))
        {
            HttpResponseMessage success = new(HttpStatusCode.OK)
            {
                Content = new StringContent("""{ "data": { "project": { "name": "GraphQL probe" } } }""",
                    Encoding.UTF8, "application/json"),
                RequestMessage = request
            };
            success.Headers.TryAddWithoutValidation("RateLimit-Limit", "600");
            success.Headers.TryAddWithoutValidation("RateLimit-Remaining", "5");
            return Task.FromResult(success);
        }

        HttpResponseMessage fallback = new(HttpStatusCode.NotFound)
        {
            Content = new StringContent("""{ "message": "not found" }""", Encoding.UTF8, "application/json"),
            RequestMessage = request
        };
        return Task.FromResult(fallback);
    }
}

internal sealed record RestProbePayload
{
    [JsonPropertyName("value")]
    public required string Value { get; init; }
}

internal sealed record GraphQLProbeVariables
{
    [JsonPropertyName("fullPath")]
    public required string FullPath { get; init; }
}

internal sealed record GraphQLProbeProject
{
    [JsonPropertyName("name")]
    public required string Name { get; init; }
}

internal sealed record GraphQLProbeData
{
    [JsonPropertyName("project")]
    public required GraphQLProbeProject Project { get; init; }
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    RespectNullableAnnotations = true)]
[JsonSerializable(typeof(RestProbePayload))]
[JsonSerializable(typeof(GraphQLProbeVariables))]
[JsonSerializable(typeof(GitLabGraphQLResponse<GraphQLProbeData>))]
internal sealed partial class HarnessJsonContext : JsonSerializerContext;
