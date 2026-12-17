// Global using directives

global using System.Diagnostics.CodeAnalysis;
global using System.Globalization;
global using System.Net;
global using System.Runtime.CompilerServices;
global using System.Text.Json;
global using System.Text.Json.Serialization.Metadata;

global using GitLab.Client.Abstractions;
global using GitLab.Client.Batching;
global using GitLab.Client.Composition;
global using GitLab.Client.Composition.WorkItems;
global using GitLab.Client.Configuration;
global using GitLab.Client.Domain;
global using GitLab.Client.GraphQL.Protocol;
global using GitLab.Client.GraphQL.WorkItems;
global using GitLab.Client.GraphQL.WorkItems.Identifiers;
global using GitLab.Client.GraphQL.WorkItems.Mutations;
global using GitLab.Client.GraphQL.WorkItems.Queries;
global using GitLab.Client.Infrastructure.GraphQL;
global using GitLab.Client.Infrastructure.Http;
global using GitLab.Client.Infrastructure.RateLimiting;
global using GitLab.Client.Infrastructure.Routing;
global using GitLab.Client.Models;
global using GitLab.Client.Models.Requests;
global using GitLab.Client.Models.Responses;
global using GitLab.Client.Query;

global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.DependencyInjection.Extensions;
global using Microsoft.Extensions.Options;

global using GitLabGraphQLJsonContext = GitLab.Client.GraphQL.Serialization.GitLabGraphQLJsonContext;
global using GitLabJsonContext = GitLab.Client.Serialization.GitLabJsonContext;