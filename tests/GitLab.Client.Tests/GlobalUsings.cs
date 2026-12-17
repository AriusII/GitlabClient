// Global using directives

global using System.Collections.Immutable;
global using System.Diagnostics;
global using System.Diagnostics.CodeAnalysis;
global using System.Globalization;
global using System.Net;
global using System.Net.Http.Headers;
global using System.Reflection;
global using System.Runtime.CompilerServices;
global using System.Security.Cryptography;
global using System.Text;
global using System.Text.Json;
global using System.Text.Json.Serialization;
global using System.Text.Json.Serialization.Metadata;

global using GitLab.Client.Abstractions;
global using GitLab.Client.Abstractions.Exceptions;
global using GitLab.Client.Batching;
global using GitLab.Client.Composition;
global using GitLab.Client.Composition.WorkItems;
global using GitLab.Client.Configuration;
global using GitLab.Client.Domain;
global using GitLab.Client.Endpoints;
global using GitLab.Client.GraphQL.Protocol;
global using GitLab.Client.GraphQL.WorkItems;
global using GitLab.Client.GraphQL.WorkItems.Connections;
global using GitLab.Client.GraphQL.WorkItems.Identifiers;
global using GitLab.Client.GraphQL.WorkItems.Models;
global using GitLab.Client.GraphQL.WorkItems.Mutations;
global using GitLab.Client.GraphQL.WorkItems.Queries;
global using GitLab.Client.GraphQL.WorkItems.Widgets;
global using GitLab.Client.GraphQL.WorkItems.Widgets.Inputs;
global using GitLab.Client.Infrastructure.GraphQL;
global using GitLab.Client.Infrastructure.Http;
global using GitLab.Client.Infrastructure.Pagination;
global using GitLab.Client.Infrastructure.RateLimiting;
global using GitLab.Client.Models;
global using GitLab.Client.Models.Requests;
global using GitLab.Client.Models.Responses;
global using GitLab.Client.OpenApiGen;
global using GitLab.Client.Query;
global using GitLab.Client.Serialization;
global using GitLab.Client.SourceGenerators;
global using GitLab.Client.Tests.TestSupport;

global using Microsoft.CodeAnalysis;
global using Microsoft.CodeAnalysis.CSharp;
global using Microsoft.CodeAnalysis.Emit;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Options;

global using GitLabGraphQLJsonContext = GitLab.Client.GraphQL.Serialization.GitLabGraphQLJsonContext;
global using GitLabJsonContext = GitLab.Client.Serialization.GitLabJsonContext;