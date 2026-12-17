namespace GitLab.Client.Composition.WorkItems;

/// <summary>
///     The independently loadable source slices of a <see cref="GitLabWorkItemComposition" />.
/// </summary>
/// <remarks>
///     The REST and GraphQL entries are intentionally separate. GitLab Work Item global IDs are opaque and must not
///     be treated as numeric REST identifiers. Widget flags select only the stable GraphQL widget fragments
///     represented by this SDK.
/// </remarks>
[Flags]
public enum GitLabWorkItemCompositionSection
{
    /// <summary>No optional source slice.</summary>
    None = 0,

    /// <summary>The REST project route DTO.</summary>
    RestProject = 1 << 0,

    /// <summary>The REST issue route DTO.</summary>
    RestIssue = 1 << 1,

    /// <summary>The deprecated-but-readable REST epic route DTO.</summary>
    LegacyRestEpic = 1 << 2,

    /// <summary>The stable GraphQL work-item projection.</summary>
    GraphQlCore = 1 << 3,

    /// <summary>The GraphQL description widget fragment.</summary>
    GraphQlDescriptionWidget = 1 << 4,

    /// <summary>The GraphQL assignees widget fragment.</summary>
    GraphQlAssigneesWidget = 1 << 5,

    /// <summary>The GraphQL health-status widget fragment.</summary>
    GraphQlHealthStatusWidget = 1 << 6,

    /// <summary>The GraphQL start/due-date widget fragment.</summary>
    GraphQlStartAndDueDateWidget = 1 << 7,

    /// <summary>The GraphQL color widget fragment.</summary>
    GraphQlColorWidget = 1 << 8,

    /// <summary>The GraphQL labels widget fragment.</summary>
    GraphQlLabelsWidget = 1 << 9,

    /// <summary>The GraphQL milestone widget fragment.</summary>
    GraphQlMilestoneWidget = 1 << 10,

    /// <summary>The GraphQL iteration widget fragment.</summary>
    GraphQlIterationWidget = 1 << 11,

    /// <summary>The GraphQL shallow hierarchy widget fragment.</summary>
    GraphQlHierarchyWidget = 1 << 12,

    /// <summary>All REST source slices.</summary>
    Rest = RestProject | RestIssue | LegacyRestEpic,

    /// <summary>All currently curated GraphQL widget fragments.</summary>
    GraphQlWidgets = GraphQlDescriptionWidget |
                     GraphQlAssigneesWidget |
                     GraphQlHealthStatusWidget |
                     GraphQlStartAndDueDateWidget |
                     GraphQlColorWidget |
                     GraphQlLabelsWidget |
                     GraphQlMilestoneWidget |
                     GraphQlIterationWidget |
                     GraphQlHierarchyWidget,

    /// <summary>Every source slice currently represented by this composition.</summary>
    All = Rest | GraphQlCore | GraphQlWidgets
}