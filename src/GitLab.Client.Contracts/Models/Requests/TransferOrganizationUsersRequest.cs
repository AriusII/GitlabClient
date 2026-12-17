using System.Text.Json.Serialization;

namespace GitLab.Client.Models.Requests;

/// <summary>Request body for transferring users to an organization.</summary>
public sealed record TransferOrganizationUsersRequest
{
    /// <summary>The IDs of the users to transfer. GitLab accepts at most 50 IDs.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required IReadOnlyList<long>? UserIds { get; init; }
}
