using GitLab.Client.Abstractions;
using GitLab.Client.Infrastructure.Http;
using GitLab.Client.Infrastructure.Routing;
using GitLab.Client.Models;
using GitLab.Client.Models.Requests;
using GitLab.Client.Query;

using GitLabJsonContext = GitLab.Client.Serialization.GitLabJsonContext;

namespace GitLab.Client.Endpoints;

internal sealed class OrganizationsClient(IGitLabApiConnection connection) : IOrganizationsClient
{
    public Task<GitLabOrganization> CreateAsync(CreateOrganizationRequest request, GitLabFileUpload? avatar = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Uri route = GitLabRouteBuilder.Create("organizations").Build();

        // GitLab's spec documents this endpoint as multipart/form-data only (it is the one place an
        // avatar can be attached - Organizations has no separate PUT .../avatar route the way groups and
        // projects do). The typed form extension retains that representation when no file is supplied.
        if (avatar is null)
        {
            return connection.PostMultipartFormAsync(
                route,
                request,
                GitLabJsonContext.Default.CreateOrganizationRequest,
                GitLabJsonContext.Default.GitLabOrganization,
                cancellationToken);
        }

        return connection.PostFileAsync(
            route,
            avatar with { FieldName = "avatar" },
            GitLabFormFields.FromRequest(request, GitLabJsonContext.Default.CreateOrganizationRequest),
            GitLabJsonContext.Default.GitLabOrganization,
            cancellationToken);
    }

    public Task DeleteAsync(long organizationId, CancellationToken cancellationToken = default)
    {
        return connection.DeleteAsync(
            GitLabRouteBuilder.Create("organizations").Segment(organizationId).Build(),
            cancellationToken);
    }

    public Task<GitLabOrganization> RestoreAsync(long organizationId, CancellationToken cancellationToken = default)
    {
        return connection.PostAsync(
            GitLabRouteBuilder.Create("organizations").Segment(organizationId).Literal("restore").Build(),
            GitLabJsonContext.Default.GitLabOrganization,
            cancellationToken);
    }

    public Task TransferUsersAsync(long organizationId, TransferOrganizationUsersRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateUserIds(request.UserIds);

        return connection.PostAsync(
            GitLabRouteBuilder.Create("organizations").Segment(organizationId).Literal("transfer_users").Build(),
            request,
            GitLabJsonContext.Default.TransferOrganizationUsersRequest,
            cancellationToken);
    }

    public IAsyncEnumerable<GitLabOrganizationUser> ListUsersAsync(long organizationId,
        OrganizationUserListOptions? options = null, CancellationToken cancellationToken = default)
    {
        ValidateUserListOptions(options);

        return connection.GetPagedAsync(
            GitLabRouteBuilder.Create("organizations").Segment(organizationId).Literal("users")
                .QueryFrom(options)
                .Build(),
            GitLabJsonContext.Default.GitLabOrganizationUserArray,
            cancellationToken);
    }

    public Task<GitLabOrganizationUser> AddUserAsync(long organizationId, AddOrganizationUserRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return connection.PostAsync(
            GitLabRouteBuilder.Create("organizations").Segment(organizationId).Literal("users").Build(),
            request,
            GitLabJsonContext.Default.AddOrganizationUserRequest,
            GitLabJsonContext.Default.GitLabOrganizationUser,
            cancellationToken);
    }

    public Task<GitLabOrganizationUser> UpdateUserAsync(long organizationId, long userId,
        UpdateOrganizationUserRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return connection.PutAsync(
            GitLabRouteBuilder.Create("organizations").Segment(organizationId).Literal("users").Segment(userId)
                .Build(),
            request,
            GitLabJsonContext.Default.UpdateOrganizationUserRequest,
            GitLabJsonContext.Default.GitLabOrganizationUser,
            cancellationToken);
    }

    public Task RemoveUserAsync(long organizationId, long userId, CancellationToken cancellationToken = default)
    {
        return connection.DeleteAsync(
            GitLabRouteBuilder.Create("organizations").Segment(organizationId).Literal("users").Segment(userId)
                .Build(),
            cancellationToken);
    }

    private static void ValidateUserIds(IReadOnlyList<long>? userIds)
    {
        if (userIds is null)
        {
            return;
        }

        if (userIds.Count > 50)
        {
            throw new ArgumentOutOfRangeException(nameof(userIds), "user_ids must contain at most 50 entries.");
        }
    }

    private static void ValidateUserListOptions(OrganizationUserListOptions? options)
    {
        if (options is null)
        {
            return;
        }

        if (options.Value.Pagination is { Length: > 0 } pagination
            && !string.Equals(pagination, "keyset", StringComparison.Ordinal))
        {
            throw new ArgumentException("Organizations users only support keyset pagination.",
                nameof(options));
        }

        if (options.Value.OrderBy is { Length: > 0 } orderBy
            && !string.Equals(orderBy, "id", StringComparison.Ordinal))
        {
            throw new ArgumentException("Organizations users can only order by id.", nameof(options));
        }

        if (options.Value.Sort is { Length: > 0 } sort
            && !string.Equals(sort, "asc", StringComparison.Ordinal)
            && !string.Equals(sort, "desc", StringComparison.Ordinal))
        {
            throw new ArgumentException("Organizations users sort must be asc or desc.", nameof(options));
        }
    }

}