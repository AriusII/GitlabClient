using System.Text.Json;

namespace GitLab.Client.Models.Requests;

/// <summary>Request body for <c>POST /orbit/query/:name</c>.</summary>
public sealed record OrbitNamedQueryRequest
{
    /// <summary>Named query parameter object.</summary>
    public JsonElement? Parameters { get; init; }

    /// <summary>Response format, for example <c>raw</c>, <c>llm</c> or <c>gql</c>. Defaults to <c>raw</c>.</summary>
    public string? ResponseFormat { get; init; }

    /// <summary>Optional frontend source subtype, for example <c>code_intelligence</c>.</summary>
    public string? SourceType { get; init; }
}
