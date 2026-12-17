# GitLab.Client

`GitLab.Client` is a typed .NET SDK for GitLab REST API v4 and GitLab GraphQL.
It is built for production services with dependency injection, async I/O, and
Native AOT/trimming-safe serialization.

The package targets GitLab 19.6 payloads and keeps GitLab 19.0 as the
compatibility floor. REST remains versioned as `v4`; GraphQL uses `/api/graphql`.
Contract provenance and coverage tracking stay pinned by the repository's
OpenAPI/manifest workflow.

## What the SDK provides

1. A discoverable root client (`IGitLabClient`) with typed per-domain APIs.
2. Injectable per-domain interfaces when consumers only need one resource area.
3. Async pagination with `IAsyncEnumerable<T>`.
4. Typed REST contracts, options objects, and API-specific exceptions.
5. GraphQL execution APIs, including Work Item helpers.
6. Fluent local batching for independent REST/GraphQL operations.

## Compatibility matrix

| Item | Value |
| :--- | :--- |
| NuGet package | `GitLab.Client` |
| Consumer runtime | .NET 11 (`net11.0`) |
| Language | C# 15 |
| GitLab REST baseline | GitLab 19.6 |
| GitLab compatibility floor | GitLab 19.0 |
| APIs | REST v4 and GraphQL |
| License | MIT |

OpenAPI and GraphQL contract pinning is tracked in
`contracts/gitlab/19.6.4/ContractProvenance.json`, with the vendored REST
specification in `contracts/gitlab/19.6.4/openapi/openapi_v3.yaml`.

`GitLab.Client` ships as a single NuGet package. Its internal assemblies are
included in that package; no additional `GitLab.Client.*` installation is
required.

## Installation

```bash
dotnet add package GitLab.Client
```

## Quick start

```csharp
using GitLab.Client.Abstractions;

using Microsoft.Extensions.DependencyInjection;

ServiceCollection services = new();

services.AddGitLabClient(
    baseAddress: new Uri("https://gitlab.example.com/api/v4/"),
    accessToken: Environment.GetEnvironmentVariable("GITLAB_TOKEN")
        ?? throw new InvalidOperationException("Set GITLAB_TOKEN first."));

await using ServiceProvider provider = services.BuildServiceProvider();

IGitLabClient gitLab = provider.GetRequiredService<IGitLabClient>();
```

For GitLab.com, use `services.AddGitLabClient(accessToken)` or the options
delegate overload.

## Fluent configuration and composition

Use the overload that best matches your app entry point:

```csharp
// Minimal setup (GitLab.com + token).
services.AddGitLabClient("glpat-...");

// Explicit self-managed base URL + token.
services.AddGitLabClient(new Uri("https://gitlab.example.com/api/v4/"), "glpat-...");

// Full options.
services.AddGitLabClient(options =>
{
    options.BaseAddress = new Uri("https://gitlab.example.com/api/v4/");
    options.AccessToken = "glpat-...";
    options.Timeout = TimeSpan.FromSeconds(60);
});

// IConfiguration binding from section "GitLab" by default.
services.AddGitLabClient(builder.Configuration);
```

The registration returns `IHttpClientBuilder`, so consumers can continue
chaining standard `HttpClientFactory` policies.

## Domain navigation + strongly typed options

```csharp
using GitLab.Client.Models;

await foreach (GitLabProject project in gitLab.Projects.ListAsync(
    new ProjectListOptions { Membership = true, MinAccessLevel = 30 },
    cancellationToken))
{
    Console.WriteLine(project.PathWithNamespace);
}
```

## Pagination, cancellation, and async-first usage

All async operations accept a trailing `CancellationToken`, and list endpoints
stream pages through `IAsyncEnumerable<T>`.

```csharp
CancellationTokenSource cts = new(TimeSpan.FromSeconds(15));

GitLabProject project = await gitLab.Projects.GetAsync("group/project", cts.Token);
```

## Batch and GraphQL composition

```csharp
using GitLab.Client.Batching;

GitLabBatchExecution batch = await gitLab.Batches
    .Create()
    .Add((c, ct) => c.Projects.GetAsync("group/project", ct), "project")
    .Add((c, ct) => c.Groups.GetAsync("group", ct), "group")
    .ExecuteAsync(cancellationToken);

IGraphQLClient graphQL = gitLab.GraphQL;
IGraphQLWorkItemsClient workItems = graphQL.WorkItems;
```

## Error model

HTTP errors map to `GitLabApiException` specializations (authentication,
authorization, not found, validation, conflict, rate-limit, and server failures).
Transport failures remain `HttpRequestException`, and cancellation remains
`OperationCanceledException`.

## Native AOT and trimming

The SDK uses source-generated `System.Text.Json` metadata and static DI wiring.
No runtime assembly scanning, runtime code generation, or `dynamic` is required.

## API references

- REST docs: <https://docs.gitlab.com/api/rest/>
- REST OpenAPI (19.6.4): <https://gitlab.com/gitlab-org/gitlab/-/raw/v19.6.4-ee/doc/api/openapi/openapi_v3.yaml>
- GraphQL docs: <https://docs.gitlab.com/api/graphql/>
- GraphQL reference (19.6): <https://docs.gitlab.com/19.6/api/graphql/reference/>

## License

MIT — see [LICENSE](./LICENSE).
