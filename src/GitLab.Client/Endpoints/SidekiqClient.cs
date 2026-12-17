using System.Text.Json;

using GitLab.Client.Abstractions;
using GitLab.Client.Infrastructure.Routing;
using GitLab.Client.Models;
using GitLab.Client.Models.Requests;
using GitLab.Client.Query;

using GitLabJsonContext = GitLab.Client.Serialization.GitLabJsonContext;

namespace GitLab.Client.Endpoints;

internal sealed class SidekiqClient(IGitLabApiConnection connection) : ISidekiqClient
{
    public Task DeleteQueueJobsAsync(string queueName, SidekiqQueueJobDeleteOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        return connection.DeleteAsync(
            GitLabRouteBuilder.Create("admin").Literal("sidekiq").Literal("queues").Escaped(queueName)
                .QueryFrom(options).Build(),
            cancellationToken);
    }

    public Task<JsonElement> GetQueueMetricsAsync(CancellationToken cancellationToken = default)
    {
        return connection.GetAsync(
            GitLabRouteBuilder.Create("sidekiq").Literal("queue_metrics").Build(),
            GitLabJsonContext.Default.JsonElement,
            cancellationToken);
    }

    public Task<JsonElement> GetProcessMetricsAsync(CancellationToken cancellationToken = default)
    {
        return connection.GetAsync(
            GitLabRouteBuilder.Create("sidekiq").Literal("process_metrics").Build(),
            GitLabJsonContext.Default.JsonElement,
            cancellationToken);
    }

    public Task<JsonElement> GetJobStatsAsync(CancellationToken cancellationToken = default)
    {
        return connection.GetAsync(
            GitLabRouteBuilder.Create("sidekiq").Literal("job_stats").Build(),
            GitLabJsonContext.Default.JsonElement,
            cancellationToken);
    }

    public Task<JsonElement> GetCompoundMetricsAsync(CancellationToken cancellationToken = default)
    {
        return connection.GetAsync(
            GitLabRouteBuilder.Create("sidekiq").Literal("compound_metrics").Build(),
            GitLabJsonContext.Default.JsonElement,
            cancellationToken);
    }

    public Task<GitLabSidekiqConcurrencyLimit> GetConcurrencyLimitAsync(string workerClass,
        CancellationToken cancellationToken = default)
    {
        return connection.GetAsync(
            ConcurrencyLimitRoute(workerClass),
            GitLabJsonContext.Default.GitLabSidekiqConcurrencyLimit,
            cancellationToken);
    }

    public Task<GitLabSidekiqConcurrencyLimit> UpdateConcurrencyLimitAsync(string workerClass,
        UpdateSidekiqConcurrencyLimitRequest request, CancellationToken cancellationToken = default)
    {
        return connection.PutAsync(
            ConcurrencyLimitRoute(workerClass),
            request,
            GitLabJsonContext.Default.UpdateSidekiqConcurrencyLimitRequest,
            GitLabJsonContext.Default.GitLabSidekiqConcurrencyLimit,
            cancellationToken);
    }

    public Task<GitLabSidekiqConcurrencyLimit> DeleteConcurrencyLimitAsync(string workerClass,
        CancellationToken cancellationToken = default)
    {
        return connection.DeleteAsync(
            ConcurrencyLimitRoute(workerClass),
            GitLabJsonContext.Default.GitLabSidekiqConcurrencyLimit,
            cancellationToken);
    }

    private static Uri ConcurrencyLimitRoute(string workerClass)
    {
        return GitLabRouteBuilder.Create("admin")
            .Literal("sidekiq")
            .Literal("concurrency_limits")
            .Escaped(workerClass)
            .Build();
    }
}