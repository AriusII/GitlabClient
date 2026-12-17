# GitLab.Client

`GitLab.Client` is a typed .NET SDK for GitLab REST API v4 and GitLab GraphQL.
It is designed for production .NET services that need explicit contracts, DI-first
composition, and async-first I/O.

The project targets GitLab 19.6 REST payloads and keeps GitLab 19.0 as the
compatibility floor. REST remains versioned as `v4`; GraphQL uses the versionless
`/api/graphql` endpoint. Exact patch-level contract support is tracked explicitly
in the OpenAPI artifacts below.

## What the SDK provides

1. Typed REST clients across core GitLab API domains, exposed through `IGitLabClient`
   and injectable per-domain interfaces.
2. Strongly typed DTOs, request/response contracts, route identifiers, and API-specific
   exception types.
3. `IHttpClientFactory` integration via `AddGitLabClient(...)`.
4. Async pagination with `IAsyncEnumerable<T>`.
5. GraphQL execution APIs, including typed document execution and Work Item helpers.
6. Bounded-concurrency local batch orchestration for independent REST/GraphQL calls.
7. Pure composition mappers with no hidden network I/O.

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

OpenAPI tracking currently remains pinned to GitLab 19.4. The operation manifest
and coverage ledger require a verified, exact source specification before they
can represent patch-level coverage for GitLab 19.6.4.

`GitLab.Client` ships as a single package. Internal assemblies are distributed inside
that package; no additional `GitLab.Client.*` package installation is required.

## Installation

```bash
dotnet add package GitLab.Client
```

## Quick start

```csharp
using GitLab.Client.Abstractions;
using GitLab.Client.Models;

using Microsoft.Extensions.DependencyInjection;

ServiceCollection services = new();

services.AddGitLabClient(options =>
{
    options.AccessToken = Environment.GetEnvironmentVariable("GITLAB_TOKEN")
        ?? throw new InvalidOperationException("The GITLAB_TOKEN environment variable is required.");
});

await using ServiceProvider provider = services.BuildServiceProvider();

IGitLabClient gitLab = provider.GetRequiredService<IGitLabClient>();
GitLabProject project = await gitLab.Projects.GetAsync("group/subgroup/project");

Console.WriteLine(project.WebUrl);
```

For self-managed GitLab, configure the REST base URL with a trailing slash:

```csharp
services.AddGitLabClient(options =>
{
    options.BaseAddress = new Uri("https://gitlab.example.com/api/v4/");
    options.AccessToken = Environment.GetEnvironmentVariable("GITLAB_TOKEN");
});
```

## Configuration and authentication

By default, the SDK targets `https://gitlab.com/api/v4/`.
Authentication supports:

- personal access tokens
- OAuth bearer tokens
- GitLab job tokens

When using `IConfiguration`, bind the `GitLab` section directly:

```csharp
builder.Services.AddGitLabClient(builder.Configuration);
```

Use secret stores or environment variables to supply credentials in application
runtime environments.

## REST usage pattern

All async methods accept a trailing `CancellationToken`, and list endpoints stream
pages through `IAsyncEnumerable<T>`.

```csharp
using GitLab.Client.Abstractions;
using GitLab.Client.Models;
using GitLab.Client.Query;

public sealed class ProjectCatalog(IProjectsClient projects)
{
    public async Task<IReadOnlyList<GitLabProject>> GetMembershipAsync(
        CancellationToken cancellationToken)
    {
        List<GitLabProject> result = [];

        await foreach (GitLabProject project in projects.ListAsync(
            new ProjectListOptions { Membership = true },
            cancellationToken))
        {
            result.Add(project);
        }

        return result;
    }
}
```

## Error model

Unsuccessful HTTP responses are mapped to `GitLabApiException` specializations
such as authentication, authorization, not found, validation, conflict, rate-limit,
and server failures.

Network failures remain `HttpRequestException`, and cancellation remains
`OperationCanceledException`, matching standard .NET behavior.

## GraphQL and Work Items

`gitLab.GraphQL` exposes direct GraphQL execution through `/api/graphql`.
Responses preserve full envelopes so callers can process partial data plus GraphQL
errors in successful HTTP responses.

For custom GraphQL documents, use source-generated `System.Text.Json` metadata
(`JsonTypeInfo<T>`) from your application context to remain AOT/trimming-safe.

## Native AOT and trimming

The SDK is designed for Native AOT and trimming:

1. JSON contracts are source-generated (`System.Text.Json`), not reflection-based.
2. Configuration binding uses the .NET configuration binding generator.
3. Internal source generators build deterministic client wiring and query projection.
4. No runtime assembly scanning, runtime code generation, or `dynamic` is required.

## Official GitLab API references

- REST API docs: <https://docs.gitlab.com/api/rest/>
- REST OpenAPI specification: <https://gitlab.com/gitlab-org/gitlab/-/raw/v19.6.4-ee/doc/api/openapi/openapi_v3.yaml>
- GraphQL API docs: <https://docs.gitlab.com/api/graphql/>
- GraphQL API reference: <https://docs.gitlab.com/19.6/api/graphql/reference/>
- 19.6.4 GraphQL schema: <https://gitlab.com/gitlab-org/gitlab/-/raw/73923d27/doc/api/graphql/reference/gitlab_schema.json>

## License

MIT — see [LICENSE](./LICENSE).
