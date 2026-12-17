namespace GitLab.Client.Models;

/// <summary>Response body for <c>/admin/sidekiq/concurrency_limits/:worker_class</c> endpoints.</summary>
public sealed record GitLabSidekiqConcurrencyLimit
{
    public string? WorkerClass { get; init; }

    public int? ClassLimit { get; init; }

    public int? EffectiveLimit { get; init; }

    public int? AdaptiveLimit { get; init; }

    public bool? DefaultLimitRequiresShardContext { get; init; }

    public bool? MiddlewareEnabled { get; init; }

    public bool? DisabledForWorker { get; init; }

    public int? OverrideLimit { get; init; }

    public int? OverrideTtl { get; init; }

    public int? RunningJobs { get; init; }

    public int? DeferredJobs { get; init; }
}
