namespace GitLab.Client.GraphQL.Protocol;

/// <summary>Relay cursor-pagination arguments for GraphQL connections.</summary>
/// <remarks>
///     This helper follows the standard Relay argument pairs:
///     <c>first</c>/<c>after</c> for forward paging and <c>last</c>/<c>before</c> for backward paging.
/// </remarks>
public sealed record GitLabGraphQLCursorPage
{
    /// <summary>The recommended maximum Relay page size used by GitLab GraphQL connections.</summary>
    public const int RecommendedMaxPageSize = 100;

    private GitLabGraphQLCursorPage(int? first, int? last, string? after, string? before)
    {
        if (first is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(first), first, "A GraphQL page size must be positive.");
        }

        if (last is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(last), last, "A GraphQL page size must be positive.");
        }

        if (first is > RecommendedMaxPageSize)
        {
            throw new ArgumentOutOfRangeException(nameof(first), first,
                $"GitLab GraphQL page sizes should not exceed {RecommendedMaxPageSize}.");
        }

        if (last is > RecommendedMaxPageSize)
        {
            throw new ArgumentOutOfRangeException(nameof(last), last,
                $"GitLab GraphQL page sizes should not exceed {RecommendedMaxPageSize}.");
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

        First = first;
        Last = last;
        After = after;
        Before = before;
    }

    /// <summary>The requested forward page size (<c>first</c>), or null when paging backward.</summary>
    public int? First { get; }

    /// <summary>The requested backward page size (<c>last</c>), or null when paging forward.</summary>
    public int? Last { get; }

    /// <summary>The cursor after which to continue a forward page, or null for the first page.</summary>
    public string? After { get; }

    /// <summary>The cursor before which to continue a backward page, or null for the last page.</summary>
    public string? Before { get; }

    /// <summary>Creates forward Relay arguments (<c>first</c>/<c>after</c>).</summary>
    public static GitLabGraphQLCursorPage Forward(int first, string? after = null)
    {
        return new GitLabGraphQLCursorPage(first, null, after, null);
    }

    /// <summary>Creates backward Relay arguments (<c>last</c>/<c>before</c>).</summary>
    public static GitLabGraphQLCursorPage Backward(int last, string? before = null)
    {
        return new GitLabGraphQLCursorPage(null, last, null, before);
    }
}
