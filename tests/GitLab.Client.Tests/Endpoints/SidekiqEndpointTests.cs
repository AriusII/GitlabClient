using System.Net;
using System.Text;
using System.Text.Json;

using GitLab.Client.Endpoints;
using GitLab.Client.Infrastructure.Http;
using GitLab.Client.Models;
using GitLab.Client.Models.Requests;
using GitLab.Client.Query;
using GitLab.Client.Tests.TestSupport;

namespace GitLab.Client.Tests.Endpoints;

public sealed class SidekiqEndpointTests
{
    private const string ConcurrencyLimitJson = """
                                                {
                                                  "worker_class": "AuthorizedProjectsWorker",
                                                  "class_limit": 10,
                                                  "effective_limit": 20,
                                                  "adaptive_limit": 5,
                                                  "default_limit_requires_shard_context": false,
                                                  "middleware_enabled": true,
                                                  "disabled_for_worker": false,
                                                  "override_limit": 20,
                                                  "override_ttl": 1800,
                                                  "running_jobs": 8,
                                                  "deferred_jobs": 1000
                                                }
                                                """;

    [Fact]
    public async Task DeleteQueueJobsAsync_EscapesTheQueueName_AndAppliesMetadataFilters()
    {
        using StubHttpMessageHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.NoContent));

        using HttpClient httpClient = new(handler) { BaseAddress = new Uri("https://gitlab.example/api/v4/") };
        GitLabApiConnection connection = new(httpClient);
        SidekiqClient repository = new(connection);

        SidekiqQueueJobDeleteOptions options = new()
        {
            OrganizationId = "1",
            GlUserId = "5",
            WorkerClass = "PostReceive",
            ArtifactUsedCdn = "true",
            MvccManifest = "abc",
            AiResource = "duo_chat"
        };

        await repository.DeleteQueueJobsAsync("high priority", options, TestContext.Current.CancellationToken);

        Assert.Equal(HttpMethod.Delete, handler.LastRequest?.Method);
        Assert.Equal(
            "https://gitlab.example/api/v4/admin/sidekiq/queues/high%20priority"
            + "?organization_id=1&gl_user_id=5&artifact_used_cdn=true"
            + "&mvcc_manifest=abc&ai_resource=duo_chat&worker_class=PostReceive",
            handler.LastRequest?.RequestUri?.AbsoluteUri);
    }

    [Fact]
    public async Task GetQueueMetricsAsync_BuildsTheNonAdminRoute_AndReturnsTheRawPayload()
    {
        const string Json = """{ "queues": { "default": { "backlog": 3, "latency": 0.1 } } }""";

        using StubHttpMessageHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(Json, Encoding.UTF8, "application/json")
        });

        using HttpClient httpClient = new(handler) { BaseAddress = new Uri("https://gitlab.example/api/v4/") };
        GitLabApiConnection connection = new(httpClient);
        SidekiqClient repository = new(connection);

        JsonElement result = await repository.GetQueueMetricsAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpMethod.Get, handler.LastRequest?.Method);
        Assert.Equal("https://gitlab.example/api/v4/sidekiq/queue_metrics",
            handler.LastRequest?.RequestUri?.AbsoluteUri);
        Assert.Equal(3, result.GetProperty("queues").GetProperty("default").GetProperty("backlog").GetInt32());
    }

    [Fact]
    public async Task GetProcessMetricsAsync_BuildsTheNonAdminRoute()
    {
        using StubHttpMessageHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        });

        using HttpClient httpClient = new(handler) { BaseAddress = new Uri("https://gitlab.example/api/v4/") };
        GitLabApiConnection connection = new(httpClient);
        SidekiqClient repository = new(connection);

        await repository.GetProcessMetricsAsync(TestContext.Current.CancellationToken);

        Assert.Equal("https://gitlab.example/api/v4/sidekiq/process_metrics",
            handler.LastRequest?.RequestUri?.AbsoluteUri);
    }

    [Fact]
    public async Task GetJobStatsAsync_BuildsTheNonAdminRoute()
    {
        using StubHttpMessageHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        });

        using HttpClient httpClient = new(handler) { BaseAddress = new Uri("https://gitlab.example/api/v4/") };
        GitLabApiConnection connection = new(httpClient);
        SidekiqClient repository = new(connection);

        await repository.GetJobStatsAsync(TestContext.Current.CancellationToken);

        Assert.Equal("https://gitlab.example/api/v4/sidekiq/job_stats", handler.LastRequest?.RequestUri?.AbsoluteUri);
    }

    [Fact]
    public async Task GetCompoundMetricsAsync_BuildsTheNonAdminRoute()
    {
        using StubHttpMessageHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        });

        using HttpClient httpClient = new(handler) { BaseAddress = new Uri("https://gitlab.example/api/v4/") };
        GitLabApiConnection connection = new(httpClient);
        SidekiqClient repository = new(connection);

        await repository.GetCompoundMetricsAsync(TestContext.Current.CancellationToken);

        Assert.Equal("https://gitlab.example/api/v4/sidekiq/compound_metrics",
            handler.LastRequest?.RequestUri?.AbsoluteUri);
    }

    [Fact]
    public async Task GetConcurrencyLimitAsync_EscapesWorkerClass_AndDeserializesTheResponse()
    {
        using StubHttpMessageHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(ConcurrencyLimitJson, Encoding.UTF8, "application/json")
        });

        using HttpClient httpClient = new(handler) { BaseAddress = new Uri("https://gitlab.example/api/v4/") };
        GitLabApiConnection connection = new(httpClient);
        SidekiqClient repository = new(connection);

        GitLabSidekiqConcurrencyLimit result = await repository.GetConcurrencyLimitAsync("Ai::RateLimited Worker",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpMethod.Get, handler.LastRequest?.Method);
        Assert.Equal(
            "https://gitlab.example/api/v4/admin/sidekiq/concurrency_limits/Ai%3A%3ARateLimited%20Worker",
            handler.LastRequest?.RequestUri?.AbsoluteUri);
        Assert.Equal("AuthorizedProjectsWorker", result.WorkerClass);
        Assert.Equal(20, result.EffectiveLimit);
        Assert.Equal(1800, result.OverrideTtl);
    }

    [Fact]
    public async Task UpdateConcurrencyLimitAsync_SendsJsonBody_AndReturnsTheUpdatedLimit()
    {
        string? sentBody = null;
        using StubHttpMessageHandler handler = new(request =>
        {
            sentBody = request.Content?.ReadAsStringAsync().GetAwaiter().GetResult();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(ConcurrencyLimitJson, Encoding.UTF8, "application/json")
            };
        });

        using HttpClient httpClient = new(handler) { BaseAddress = new Uri("https://gitlab.example/api/v4/") };
        GitLabApiConnection connection = new(httpClient);
        SidekiqClient repository = new(connection);

        GitLabSidekiqConcurrencyLimit result = await repository.UpdateConcurrencyLimitAsync(
            "AuthorizedProjectsWorker",
            new UpdateSidekiqConcurrencyLimitRequest { Limit = null, Ttl = 3600 },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpMethod.Put, handler.LastRequest?.Method);
        Assert.Equal("https://gitlab.example/api/v4/admin/sidekiq/concurrency_limits/AuthorizedProjectsWorker",
            handler.LastRequest?.RequestUri?.AbsoluteUri);
        Assert.Equal("""{"limit":null,"ttl":3600}""", sentBody);
        Assert.Equal(10, result.ClassLimit);
    }

    [Fact]
    public async Task DeleteConcurrencyLimitAsync_HitsTheDeleteRoute_AndReturnsThePayload()
    {
        using StubHttpMessageHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(ConcurrencyLimitJson, Encoding.UTF8, "application/json")
        });

        using HttpClient httpClient = new(handler) { BaseAddress = new Uri("https://gitlab.example/api/v4/") };
        GitLabApiConnection connection = new(httpClient);
        SidekiqClient repository = new(connection);

        GitLabSidekiqConcurrencyLimit result = await repository.DeleteConcurrencyLimitAsync("AuthorizedProjectsWorker",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpMethod.Delete, handler.LastRequest?.Method);
        Assert.Equal("https://gitlab.example/api/v4/admin/sidekiq/concurrency_limits/AuthorizedProjectsWorker",
            handler.LastRequest?.RequestUri?.AbsoluteUri);
        Assert.Equal(1000, result.DeferredJobs);
    }
}