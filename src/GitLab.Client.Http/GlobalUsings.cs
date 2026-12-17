// Global using directives

global using System.Buffers;
global using System.Collections.ObjectModel;
global using System.Diagnostics.CodeAnalysis;
global using System.Globalization;
global using System.Net;
global using System.Net.Http.Headers;
global using System.Runtime.CompilerServices;
global using System.Text;
global using System.Text.Json;
global using System.Text.Json.Nodes;
global using System.Text.Json.Serialization;
global using System.Text.Json.Serialization.Metadata;

global using GitLab.Client.Abstractions;
global using GitLab.Client.Abstractions.Exceptions;
global using GitLab.Client.Configuration;
global using GitLab.Client.GraphQL.Protocol;
global using GitLab.Client.Infrastructure.Pagination;
global using GitLab.Client.Infrastructure.RateLimiting;
global using GitLab.Client.Models.Responses;

global using Microsoft.Extensions.Options;

global using GitLabGraphQLJsonContext = GitLab.Client.GraphQL.Serialization.GitLabGraphQLJsonContext;
global using GitLabJsonContext = GitLab.Client.Serialization.GitLabJsonContext;