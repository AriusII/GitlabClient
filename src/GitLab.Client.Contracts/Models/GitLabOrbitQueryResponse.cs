using System.Text.Json;

namespace GitLab.Client.Models;

/// <summary>Response body for <c>POST /orbit/query</c> and <c>POST /orbit/query/:name</c>.</summary>
public sealed record GitLabOrbitQueryResponse
{
    /// <summary>
    ///     Query result payload. Orbit returns either an object payload or an empty string when no result is
    ///     available.
    /// </summary>
    public required JsonElement Result { get; init; }

    /// <summary>The type of query that was run.</summary>
    public required string QueryType { get; init; }

    /// <summary>Compiled backend query strings, when Orbit includes them for debugging.</summary>
    public IReadOnlyList<string>? RawQueryStrings { get; init; }

    /// <summary>The number of rows in the returned page.</summary>
    public required int RowCount { get; init; }
}
