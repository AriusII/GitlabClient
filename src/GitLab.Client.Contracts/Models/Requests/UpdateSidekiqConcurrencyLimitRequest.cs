using System.Text.Json.Serialization;

namespace GitLab.Client.Models.Requests;

/// <summary>Request body for <c>PUT /admin/sidekiq/concurrency_limits/:worker_class</c>.</summary>
public sealed record UpdateSidekiqConcurrencyLimitRequest
{
    /// <summary>
    ///     Concurrency override limit. The schema requires the member and accepts explicit
    ///     <see langword="null" />, so it must still be written when null.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required int? Limit { get; init; }

    /// <summary>Override lifetime in seconds. Defaults to 1800 and must be between 1 and 86400.</summary>
    public int? Ttl { get; init; }
}
