# GitLab.Client — Contributor instructions

## Project baseline

This is a .NET 11/C# 15 GitLab REST API v4 and GraphQL SDK. Keep the
compatibility floor at GitLab 19.x, model payloads from a verified pinned
OpenAPI specification, and preserve Native AOT/trimming safety with
source-generated JSON serialization.
