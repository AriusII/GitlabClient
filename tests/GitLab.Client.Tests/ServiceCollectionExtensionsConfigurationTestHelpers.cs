namespace GitLab.Client.Tests;

internal static class ServiceCollectionExtensionsConfigurationTestHelpers
{
    public static void AddGitLabClientWithNullServices(IConfiguration configuration)
    {
        IServiceCollection services = null!;
        services.AddGitLabClient(configuration);
    }
}