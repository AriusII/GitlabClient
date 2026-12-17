namespace GitLab.Client.Endpoints;

internal sealed class ComplianceSettingsClient(IGitLabApiConnection connection) : IComplianceSettingsClient
{
    public Task<GitLabCompliancePolicySettings> GetAsync(CancellationToken cancellationToken = default)
    {
        return connection.GetAsync(
            GitLabRouteBuilder.Create("admin").Literal("security").Literal("compliance_policy_settings").Build(),
            GitLabJsonContext.Default.GitLabCompliancePolicySettings,
            cancellationToken);
    }

    public Task<GitLabCompliancePolicySettings> UpdateAsync(UpdateCompliancePolicySettingsRequest request,
        CancellationToken cancellationToken = default)
    {
        return connection.PutAsync(
            GitLabRouteBuilder.Create("admin").Literal("security").Literal("compliance_policy_settings").Build(),
            request,
            GitLabJsonContext.Default.UpdateCompliancePolicySettingsRequest,
            GitLabJsonContext.Default.GitLabCompliancePolicySettings,
            cancellationToken);
    }

    public Task SetExternalControlStatusAsync(ProjectId projectId, long controlId,
        SetComplianceExternalControlStatusRequest request, CancellationToken cancellationToken = default)
    {
        return connection.PatchAsync(
            GitLabRouteBuilder.Create("projects").Segment(projectId).Literal("compliance_external_controls")
                .Segment(controlId).Literal("status").Build(),
            request,
            GitLabJsonContext.Default.SetComplianceExternalControlStatusRequest,
            cancellationToken);
    }
}