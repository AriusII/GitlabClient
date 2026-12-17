// Global using directives

global using System.Globalization;
global using System.Net;
global using System.Net.Http.Headers;
global using System.Text;
global using System.Text.Json;

global using GitLab.Client.Abstractions;
global using GitLab.Client.Abstractions.Exceptions;
global using GitLab.Client.Configuration;
global using GitLab.Client.DependencyInjection;
global using GitLab.Client.Domain;
global using GitLab.Client.Endpoints;
global using GitLab.Client.Infrastructure.Http;
global using GitLab.Client.Models;
global using GitLab.Client.Models.Requests;
global using GitLab.Client.Models.Responses;
global using GitLab.Client.Query;
global using GitLab.Client.Serialization;
global using GitLab.Client.Tests.TestSupport;

global using Microsoft.Extensions.DependencyInjection;

global using GitLabJsonContext = GitLab.Client.Serialization.GitLabJsonContext;