# GitLab.Client

`GitLab.Client` is a typed .NET SDK for GitLab REST API v4 and GraphQL.
It is designed for production services that need clear contracts, DI-first
composition, async-first APIs, and Native AOT/trimming-friendly behavior.

## Why this project exists

The goal is to provide a strongly typed alternative to manual GitLab HTTP calls:

1. **Typed contracts and options** for safer request/response handling.
2. **Fluent root client (`IGitLabClient`)** for discoverable domain navigation.
3. **Injectable per-domain interfaces** when consumers only need specific areas.
4. **Built-in async pagination** via `IAsyncEnumerable<T>`.
5. **REST + GraphQL support** including Work Item GraphQL helpers.
6. **Local batching** for independent operations in one fluent flow.

## Compatibility and support

| Item | Value |
| :--- | :--- |
| NuGet package | `GitLab.Client` |
| Runtime target | .NET 11 (`net11.0`) |
| Language | C# 15 |
| GitLab baseline | 19.6.x |
| GitLab compatibility floor | 19.0 |
| REST endpoint family | v4 |
| GraphQL endpoint | `/api/graphql` |

Contract provenance is pinned to GitLab 19.6.4 artifacts:

- `contracts/gitlab/19.6.4/ContractProvenance.json`
- `contracts/gitlab/19.6.4/openapi/openapi_v3.yaml`

## Installation

```bash
dotnet add package GitLab.Client
```

The distribution model is intentionally simple: one package (`GitLab.Client`)
contains the public client surface and its internal implementation assemblies.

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

For GitLab.com, `services.AddGitLabClient("glpat-...")` is available.

## Typical usage patterns

```csharp
// IConfiguration binding (section "GitLab" by default).
services.AddGitLabClient(builder.Configuration);

// Domain navigation + strongly typed options + cancellation.
await foreach (GitLabProject project in gitLab.Projects.ListAsync(
    new ProjectListOptions { Membership = true, MinAccessLevel = 30 },
    cancellationToken))
{
    Console.WriteLine(project.PathWithNamespace);
}
```

```csharp
// Local composition for independent calls.
GitLabBatchExecution batch = await gitLab.Batches
    .Create()
    .Add((c, ct) => c.Projects.GetAsync("group/project", ct), "project")
    .Add((c, ct) => c.Groups.GetAsync("group", ct), "group")
    .ExecuteAsync(cancellationToken);

IGraphQLClient graphQl = gitLab.GraphQL;
IGraphQLWorkItemsClient workItems = graphQl.WorkItems;
```

## Error behavior

HTTP API failures map to typed `GitLabApiException` specializations
(authentication, authorization, validation, not found, conflict, rate limit,
server errors). Transport and cancellation keep standard .NET behavior.

## Native AOT and trimming

The SDK uses source-generated `System.Text.Json` metadata and static DI wiring.
No runtime reflection-based serialization discovery is required.

## References

- REST docs: <https://docs.gitlab.com/api/rest/>
- REST OpenAPI (19.6.4): <https://gitlab.com/gitlab-org/gitlab/-/raw/v19.6.4-ee/doc/api/openapi/openapi_v3.yaml>
- GraphQL docs: <https://docs.gitlab.com/api/graphql/>
- GraphQL reference (19.6): <https://docs.gitlab.com/19.6/api/graphql/reference/>

## License

MIT — see [LICENSE](./LICENSE).
