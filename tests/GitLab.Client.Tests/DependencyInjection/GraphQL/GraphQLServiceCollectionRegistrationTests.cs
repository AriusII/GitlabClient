namespace GitLab.Client.Tests.DependencyInjection.GraphQL;

/// <summary>
///     Verifies that GraphQL joins the existing client composition root without creating a second HTTP
///     pipeline or a separately scoped endpoint client.
/// </summary>
public sealed class GraphQlServiceCollectionRegistrationTests
{
    [Fact]
    public void AddGitLabClient_RegistersTheSharedGraphQLTransportAsASingleton()
    {
        using ServiceProvider provider = BuildProvider(out ServiceCollection services);

        ServiceDescriptor descriptor = Assert.Single(services,
            candidate => candidate.ServiceType == typeof(IGitLabGraphQlConnection));

        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
        Assert.IsType<GitLabGraphQlConnection>(provider.GetRequiredService<IGitLabGraphQlConnection>());
        Assert.Same(
            provider.GetRequiredService<IGitLabGraphQlConnection>(),
            provider.GetRequiredService<IGitLabGraphQlConnection>());
    }

    [Fact]
    public void AddGitLabClient_ResolvesOneGraphQLClientThroughTheRootAggregate()
    {
        using ServiceProvider provider = BuildProvider(out ServiceCollection services);

        IGraphQlClient directlyResolved = provider.GetRequiredService<IGraphQlClient>();
        IGitLabClient root = provider.GetRequiredService<IGitLabClient>();

        ServiceDescriptor descriptor = Assert.Single(services,
            candidate => candidate.ServiceType == typeof(IGraphQlClient));

        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
        Assert.Same(directlyResolved, root.GraphQl);
        Assert.Same(directlyResolved, provider.GetRequiredService<IGraphQlClient>());
    }

    [Fact]
    public void AddGitLabClient_RegistersWorkItemsAsTheGraphQLClientView()
    {
        using ServiceProvider provider = BuildProvider(out ServiceCollection services);

        IGraphQlClient graphQl = provider.GetRequiredService<IGraphQlClient>();
        IGraphQlWorkItemsClient directlyResolved = provider.GetRequiredService<IGraphQlWorkItemsClient>();

        ServiceDescriptor descriptor = Assert.Single(services,
            candidate => candidate.ServiceType == typeof(IGraphQlWorkItemsClient));

        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
        Assert.Same(graphQl.WorkItems, directlyResolved);
        Assert.Same(directlyResolved, provider.GetRequiredService<IGraphQlWorkItemsClient>());
    }

    private static ServiceProvider BuildProvider(out ServiceCollection services)
    {
        services = new ServiceCollection();
        services.AddGitLabClient(options => options.AccessToken = "glpat-test-token");
        return services.BuildServiceProvider();
    }
}