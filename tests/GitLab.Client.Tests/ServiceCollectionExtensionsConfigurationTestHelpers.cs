using Microsoft.Extensions.Configuration;

namespace GitLab.Client.Tests;

file static class ServiceCollectionExtensionsConfigurationTestHelpers
{
    public static void AddGitLabClientWithNullServices(IConfiguration configuration)
    {
        IServiceCollection services = null!;
        services.AddGitLabClient(configuration);
    }
}