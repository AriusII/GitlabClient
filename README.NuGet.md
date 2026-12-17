# GitLab.Client

Typed .NET SDK for GitLab REST API v4 and GraphQL, designed for DI-first and
async-first application code.

## Installation

```bash
dotnet add package GitLab.Client
```

Only one package is required for public APIs, contracts, routing, and transport.

## Requirements

| Item                       | Value               |
|:---------------------------|:--------------------|
| Runtime                    | .NET 11 (`net11.0`) |
| Language                   | C# 15               |
| GitLab REST baseline       | 19.6                |
| GitLab compatibility floor | 19.0                |
| APIs                       | REST v4 and GraphQL |

Supported authentication modes include personal access tokens, OAuth bearer
tokens, and GitLab job tokens.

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

## Fluent usage patterns

```csharp
// GitLab.com default host.
services.AddGitLabClient("glpat-...");

// IConfiguration binding from section "GitLab".
services.AddGitLabClient(builder.Configuration);

// Domain navigation + typed options + cancellation.
await foreach (GitLabProject project in gitLab.Projects.ListAsync(
    new ProjectListOptions { Membership = true },
    cancellationToken))
{
    Console.WriteLine(project.PathWithNamespace);
}
```

`gitLab.Batches` coordinates independent calls, and `gitLab.GraphQL` exposes
typed GraphQL execution (including Work Item helpers).

## Native AOT and trimming

The package uses source-generated `System.Text.Json` metadata and static service
wiring to stay trimming- and Native AOT-friendly.

## Documentation and references

- Repository: <https://github.com/AriusII/GitlabClient>
- GitLab REST API docs: <https://docs.gitlab.com/api/rest/>
- GitLab REST OpenAPI (19.6.4): <https://gitlab.com/gitlab-org/gitlab/-/raw/v19.6.4-ee/doc/api/openapi/openapi_v3.yaml>
- GitLab GraphQL docs: <https://docs.gitlab.com/api/graphql/>
- GitLab GraphQL reference (19.6): <https://docs.gitlab.com/19.6/api/graphql/reference/>

## License

MIT — <https://github.com/AriusII/GitlabClient/blob/main/LICENSE>
