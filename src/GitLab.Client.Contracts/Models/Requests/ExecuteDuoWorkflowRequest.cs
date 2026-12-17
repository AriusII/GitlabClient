namespace GitLab.Client.Models.Requests;

/// <summary>Optional Workhorse server-side execution parameters for a Duo workflow.</summary>
public sealed record ExecuteDuoWorkflowRequest
{
    public string? ProjectId { get; init; }
    public string? NamespaceId { get; init; }
    public string? RootNamespaceId { get; init; }
    public long? AiCatalogItemVersionId { get; init; }
    public string? ClientType { get; init; }
    public string? UserSelectedModelIdentifier { get; init; }
    public bool? Detached { get; init; }
}
