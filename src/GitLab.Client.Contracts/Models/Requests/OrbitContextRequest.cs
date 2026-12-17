using System.Text.Json.Serialization;

namespace GitLab.Client.Models.Requests;

/// <summary>Request body for <c>POST /orbit/context</c>.</summary>
public sealed record OrbitContextRequest
{
    /// <summary>
    ///     Token list to resolve. The schema requires the member and accepts explicit
    ///     <see langword="null" />, so it must still be written when null.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required IReadOnlyList<string>? Tokens { get; init; }

    /// <summary>Whether to include the graph neighborhood expansion for the resolved entity.</summary>
    public bool? Expand { get; init; }

    /// <summary>Response format, either <c>raw</c> or <c>llm</c>. Defaults to <c>raw</c>.</summary>
    public string? ResponseFormat { get; init; }
}
