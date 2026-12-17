[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

dotnet run --project tools/GitLab.Client.OpenApiGen/GitLab.Client.OpenApiGen.csproj -- --verify-contracts
dotnet run --project tools/GitLab.Client.OpenApiGen/GitLab.Client.OpenApiGen.csproj -- --verify

Write-Host "Verified pinned GitLab REST/GraphQL contract provenance and OpenAPI operation inventory."
