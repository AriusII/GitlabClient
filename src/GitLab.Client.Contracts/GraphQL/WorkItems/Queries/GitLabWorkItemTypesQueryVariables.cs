using System.Text.Json.Serialization;

namespace GitLab.Client.GraphQL.WorkItems.Queries;

/// <summary>Variables for a curated cursor-paginated namespace work-item-types query.</summary>
public sealed record GitLabWorkItemTypesQueryVariables
{
    /// <summary>Initializes a namespace work-item-types page request.</summary>
    /// <param name="fullPath">The full path of the target project or group namespace.</param>
    /// <param name="first">The positive forward page size (<c>first</c>), or null when paging backward.</param>
    /// <param name="after">The non-empty forward cursor (<c>after</c>), or null for the first forward page.</param>
    /// <param name="last">The positive backward page size (<c>last</c>), or null when paging forward.</param>
    /// <param name="before">The non-empty backward cursor (<c>before</c>), or null for the last backward page.</param>
    /// <exception cref="ArgumentException">
    ///     <paramref name="fullPath" />, <paramref name="after" />, or <paramref name="before" /> is blank, or both
    ///     <paramref name="first" /> and <paramref name="last" /> are supplied.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="first" /> or <paramref name="last" /> is zero or negative.
    /// </exception>
    public GitLabWorkItemTypesQueryVariables(
        string fullPath,
        int? first = null,
        string? after = null,
        int? last = null,
        string? before = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullPath);

        if (first is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(first), first, "A GraphQL page size must be positive.");
        }

        if (last is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(last), last, "A GraphQL page size must be positive.");
        }

        if (first is not null && last is not null)
        {
            throw new ArgumentException("Relay paging accepts either first or last, not both.");
        }

        if (after is not null && string.IsNullOrWhiteSpace(after))
        {
            throw new ArgumentException("A GraphQL cursor cannot be blank.", nameof(after));
        }

        if (before is not null && string.IsNullOrWhiteSpace(before))
        {
            throw new ArgumentException("A GraphQL cursor cannot be blank.", nameof(before));
        }

        FullPath = fullPath;
        First = first;
        After = after;
        Last = last;
        Before = before;
    }

    /// <summary>The full path of the target project or group namespace.</summary>
    [JsonPropertyName("fullPath")]
    public string FullPath { get; }

    /// <summary>The requested maximum node count, or null when the operation supplies its own default.</summary>
    [JsonPropertyName("first")]
    public int? First { get; }

    /// <summary>The cursor after which to return nodes, or null for the first page.</summary>
    [JsonPropertyName("after")]
    public string? After { get; }

    /// <summary>The requested maximum node count for backward paging, or null for forward/default paging.</summary>
    [JsonPropertyName("last")]
    public int? Last { get; }

    /// <summary>The cursor before which to return nodes, or null for backward/default paging from the end.</summary>
    [JsonPropertyName("before")]
    public string? Before { get; }
}