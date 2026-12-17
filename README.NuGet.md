# GitLab.Client

Typed .NET SDK for GitLab REST API v4 and GraphQL, designed for DI-first and
async-first application architectures.

## Installation

```bash
dotnet add package GitLab.Client
```

Only one package is required. It includes the public API, contracts, routing,
and HTTP transport layers.

## Requirements

| Item | Value |
| :--- | :--- |
| Runtime | .NET 11 (`net11.0`) |
| Language | C# 15 |
| GitLab REST baseline | 19.6 |
| GitLab compatibility floor | 19.0 |
| APIs | REST v4 and GraphQL |
| Dependency injection | `Microsoft.Extensions.DependencyInjection` |

A GitLab token is required. Supported authentication modes include personal access
tokens, OAuth bearer tokens, and GitLab job tokens.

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
GitLabProject project = await gitLab.Projects.GetAsync("group/project");

Console.WriteLine(project.WebUrl);
```

For self-managed GitLab:

```csharp
services.AddGitLabClient(options =>
{
    options.BaseAddress = new Uri("https://gitlab.example.com/api/v4/");
    options.AccessToken = Environment.GetEnvironmentVariable("GITLAB_TOKEN");
});
```

You can also configure from `IConfiguration`:

```csharp
builder.Services.AddGitLabClient(builder.Configuration);
```

## Core capabilities

1. Typed REST clients and contracts across GitLab domains.
2. Async pagination with `IAsyncEnumerable<T>`.
3. API-specific exception model for common GitLab failure categories.
4. Typed GraphQL execution (including Work Item helpers).
5. Local bounded-concurrency batch execution for independent operations.
6. Pure DTO composition mappers with no implicit network calls.

## Native AOT and trimming

The package is designed for Native AOT and trimming. JSON serialization relies on
source generation (`System.Text.Json`), and DI/configuration wiring avoids
runtime reflection-based discovery patterns.

## Documentation and references

- Repository: <https://github.com/AriusII/GitlabClient>
- GitLab REST API: <https://docs.gitlab.com/api/rest/>
- GitLab REST OpenAPI 19.6.4 specification: <https://gitlab.com/gitlab-org/gitlab/-/raw/v19.6.4-ee/doc/api/openapi/openapi_v3.yaml>
- GitLab GraphQL API: <https://docs.gitlab.com/api/graphql/>
- GitLab GraphQL 19.6 reference: <https://docs.gitlab.com/19.6/api/graphql/reference/>

## License

MIT — <https://github.com/AriusII/GitlabClient/blob/main/LICENSE>
