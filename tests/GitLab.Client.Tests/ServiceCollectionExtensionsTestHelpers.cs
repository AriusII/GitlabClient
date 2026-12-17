namespace GitLab.Client.Tests;

file static class ServiceCollectionExtensionsTestHelpers
{
    public static void AddGitLabClientWithNullServices(string accessToken)
    {
        IServiceCollection services = null!;
        services.AddGitLabClient(accessToken);
    }
}