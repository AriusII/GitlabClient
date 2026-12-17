using GitLab.Client.Models;
using GitLab.Client.Models.Requests;
using GitLab.Client.Query;

namespace GitLab.Client.Abstractions;

/// <summary>
///     Wraps the GitLab "Organizations" API area (<c>/organizations</c>) - the newer top-level container
///     GitLab is building above groups. Introduced in GitLab 17.5 and still experimental as of 19.4, so
///     the spec exposes creation, soft-delete, and restore.
/// </summary>
public interface IOrganizationsClient
{
    /// <summary>
    ///     Creates an organization (<c>POST /organizations</c>).
    ///     <para>
    ///         GitLab documents this endpoint as <c>multipart/form-data</c> so the optional avatar can ride
    ///         along with it - there is no separate avatar route the way there is for groups and projects.
    ///         Pass <paramref name="avatar" /> to attach one; the stream is read but not disposed. Leaving
    ///         it null - the common case - still sends the typed request as <c>multipart/form-data</c>,
    ///         because that is the media type declared by the route.
    ///     </para>
    /// </summary>
    Task<GitLabOrganization> CreateAsync(CreateOrganizationRequest request, GitLabFileUpload? avatar = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Soft-deletes an organization (<c>DELETE /organizations/:id</c>). GitLab answers
    ///     <c>202 Accepted</c>.
    /// </summary>
    Task DeleteAsync(long organizationId, CancellationToken cancellationToken = default);

    /// <summary>Restores a soft-deleted organization (<c>POST /organizations/:id/restore</c>).</summary>
    Task<GitLabOrganization> RestoreAsync(long organizationId, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Transfers ownership of users, their personal namespaces and projects to an organization
    ///     (<c>POST /organizations/:id/transfer_users</c>).
    /// </summary>
    Task TransferUsersAsync(long organizationId, TransferOrganizationUsersRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Streams users in an organization (<c>GET /organizations/:id/users</c>). GitLab supports keyset
    ///     pagination only for this route.
    /// </summary>
    IAsyncEnumerable<GitLabOrganizationUser> ListUsersAsync(long organizationId,
        OrganizationUserListOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>Adds a user to an organization (<c>POST /organizations/:id/users</c>).</summary>
    Task<GitLabOrganizationUser> AddUserAsync(long organizationId, AddOrganizationUserRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Updates an organization user's access level (<c>PUT /organizations/:id/users/:user_id</c>).</summary>
    Task<GitLabOrganizationUser> UpdateUserAsync(long organizationId, long userId,
        UpdateOrganizationUserRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Removes a user from an organization (<c>DELETE /organizations/:id/users/:user_id</c>).</summary>
    Task RemoveUserAsync(long organizationId, long userId, CancellationToken cancellationToken = default);
}