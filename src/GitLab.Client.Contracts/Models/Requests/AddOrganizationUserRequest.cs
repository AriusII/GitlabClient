using System.Text.Json.Serialization;

namespace GitLab.Client.Models.Requests;

/// <summary>Request body for adding a user to an organization.</summary>
public sealed record AddOrganizationUserRequest
{
    /// <summary>Username of the user to add.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required string? Username { get; init; }

    /// <summary>Access level: <c>default</c> or <c>owner</c>.</summary>
    public string? AccessLevel { get; init; }
}
