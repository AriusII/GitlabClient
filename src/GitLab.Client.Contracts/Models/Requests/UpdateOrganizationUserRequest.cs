namespace GitLab.Client.Models.Requests;

/// <summary>Request body for updating a user's organization access level.</summary>
public sealed record UpdateOrganizationUserRequest
{
    /// <summary>Access level: <c>default</c> or <c>owner</c>.</summary>
    public required string AccessLevel { get; init; }
}
