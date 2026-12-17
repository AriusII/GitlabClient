# GitLab.Client — Contributor instructions

## Project baseline

- .NET 11 (`net11.0`) / C# 15 SDK for GitLab REST API v4 and GraphQL.
- Compatibility floor: GitLab 19.x.
- Contract provenance must remain pinned to a verified GitLab OpenAPI source.
- Serialization and transport must stay Native AOT/trimming-safe through
  source-generated `System.Text.Json` metadata.
- Repository prose, XML docs, and user-facing messages must be English.

## Architecture and public API conventions

- `IGitLabClient` is the primary fluent entry point (root navigation for domains,
  GraphQL, batching, and local composition mappers).
- Per-domain interfaces must remain directly injectable (for focused consumers).
- Strongly typed options objects are preferred over ad-hoc dictionaries.
- Additive public API changes must be reflected in
  `src/GitLab.Client/PublicAPI.Unshipped.txt`.
- Avoid binary-breaking public API changes unless explicitly planned.

## Packaging layout invariants

- Publish exactly one distributable package:
  `src/GitLab.Client/GitLab.Client.csproj`.
- Internal assemblies are implementation detail assets within that package; do not
  require consumers to install separate `GitLab.Client.*` packages.
- Keep package layout validation green (`Verify-NuGetPackage.ps1`).

## Build, test, pack, and AOT commands

Run from repository root:

```bash
dotnet restore GitlabClient.slnx
dotnet build GitlabClient.slnx -c Release --no-restore
dotnet test --solution GitlabClient.slnx -c Release --no-build --no-restore
dotnet pack src/GitLab.Client/GitLab.Client.csproj -c Release --no-build --no-restore --output ./artifacts
pwsh ./.github/scripts/Verify-NuGetPackage.ps1 -ArtifactsDirectory ./artifacts
dotnet restore samples/GitLab.Client.AotHarness/GitLab.Client.AotHarness.csproj
dotnet publish samples/GitLab.Client.AotHarness/GitLab.Client.AotHarness.csproj -c Release -r win-x64 --no-restore
```

## Quality invariants

- Keep warnings-as-errors and analyzer cleanliness.
- Preserve async/cancellation behavior and HTTP transport semantics.
- Keep source-generated JSON contexts authoritative; avoid runtime type-based JSON
  metadata resolution.
- Keep contributor-facing documentation aligned with the actual public API and
  usage patterns.
