namespace GitLab.Client.Composition.WorkItems;

/// <summary>Availability metadata for every source slice supported by a work-item composition.</summary>
public sealed record GitLabWorkItemCompositionSources
{
    /// <summary>Status of the REST project DTO.</summary>
    public required GitLabWorkItemCompositionSourceStatus RestProject { get; init; }

    /// <summary>Status of the REST issue DTO.</summary>
    public required GitLabWorkItemCompositionSourceStatus RestIssue { get; init; }

    /// <summary>Status of the legacy REST epic DTO.</summary>
    public required GitLabWorkItemCompositionSourceStatus LegacyRestEpic { get; init; }

    /// <summary>Status of the stable GraphQL work-item DTO.</summary>
    public required GitLabWorkItemCompositionSourceStatus GraphQlCore { get; init; }

    /// <summary>Status of the GraphQL description widget fragment.</summary>
    public required GitLabWorkItemCompositionSourceStatus GraphQlDescriptionWidget { get; init; }

    /// <summary>Status of the GraphQL assignees widget fragment.</summary>
    public required GitLabWorkItemCompositionSourceStatus GraphQlAssigneesWidget { get; init; }

    /// <summary>Status of the GraphQL health-status widget fragment.</summary>
    public required GitLabWorkItemCompositionSourceStatus GraphQlHealthStatusWidget { get; init; }

    /// <summary>Status of the GraphQL start/due-date widget fragment.</summary>
    public required GitLabWorkItemCompositionSourceStatus GraphQlStartAndDueDateWidget { get; init; }

    /// <summary>Status of the GraphQL color widget fragment.</summary>
    public required GitLabWorkItemCompositionSourceStatus GraphQlColorWidget { get; init; }

    /// <summary>Status of the GraphQL labels widget fragment.</summary>
    public required GitLabWorkItemCompositionSourceStatus GraphQlLabelsWidget { get; init; }

    /// <summary>Status of the GraphQL milestone widget fragment.</summary>
    public required GitLabWorkItemCompositionSourceStatus GraphQlMilestoneWidget { get; init; }

    /// <summary>Status of the GraphQL iteration widget fragment.</summary>
    public required GitLabWorkItemCompositionSourceStatus GraphQlIterationWidget { get; init; }

    /// <summary>Status of the GraphQL shallow hierarchy widget fragment.</summary>
    public required GitLabWorkItemCompositionSourceStatus GraphQlHierarchyWidget { get; init; }
}