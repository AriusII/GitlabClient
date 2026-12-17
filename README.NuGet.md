# GitLab.Client

Typed .NET SDK for GitLab REST API v4 and GraphQL, built for dependency
injection, async workflows, and AOT/trimming-safe applications.

## Installation

```bash
dotnet add package GitLab.Client
```

Only one package is needed. Public APIs, contracts, routing, and transport
assemblies are included in the same distribution.

## Package scope

- Typed root client: `IGitLabClient`
- Injectable per-domain clients
- Async pagination (`IAsyncEnumerable<T>`)
- GraphQL execution API + Work Item helpers
- Local batching API for independent operations

## Requirements

| Item | Value |
| :--- | :--- |
| Runtime | .NET 11 (`net11.0`) |
| Language | C# 15 |
| GitLab baseline | 19.6.x |
| GitLab compatibility floor | 19.0 |
| API families | REST v4 and GraphQL |

Supported authentication includes personal access tokens, OAuth bearer tokens,
and GitLab CI job tokens.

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

## Common patterns

```csharp
// GitLab.com shortcut
services.AddGitLabClient("glpat-...");

// IConfiguration binding from section "GitLab"
services.AddGitLabClient(builder.Configuration);
```

```csharp
await foreach (GitLabProject project in gitLab.Projects.ListAsync(
    new ProjectListOptions { Membership = true },
    cancellationToken))
{
    Console.WriteLine(project.PathWithNamespace);
}
```

## Native AOT and trimming

`GitLab.Client` relies on source-generated `System.Text.Json` metadata and
static wiring. It does not depend on runtime reflection-based JSON metadata
discovery.

## References

- Repository: <https://github.com/AriusII/GitlabClient>
- REST docs: <https://docs.gitlab.com/api/rest/>
- REST OpenAPI (19.6.4): <https://gitlab.com/gitlab-org/gitlab/-/raw/v19.6.4-ee/doc/api/openapi/openapi_v3.yaml>
- GraphQL docs: <https://docs.gitlab.com/api/graphql/>
- GraphQL reference (19.6): <https://docs.gitlab.com/19.6/api/graphql/reference/>

## License

MIT — <https://github.com/AriusII/GitlabClient/blob/main/LICENSE>
