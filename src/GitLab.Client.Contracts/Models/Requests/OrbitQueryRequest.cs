using System.Text.Json.Serialization;

namespace GitLab.Client.Models.Requests;

/// <summary>Request body for <c>POST /orbit/query</c>.</summary>
public sealed record OrbitQueryRequest
{
    /// <summary>
    ///     Query text. The schema requires the member and accepts explicit <see langword="null" />, so it
    ///     must still be written when null.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required string? Query { get; init; }

    /// <summary>Response format, for example <c>raw</c>, <c>llm</c> or <c>gql</c>. Defaults to <c>raw</c>.</summary>
    public string? ResponseFormat { get; init; }

    /// <summary>Optional frontend source subtype, for example <c>code_intelligence</c>.</summary>
    public string? SourceType { get; init; }
}
