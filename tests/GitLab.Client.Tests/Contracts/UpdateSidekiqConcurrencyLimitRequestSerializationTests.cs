using System.Text.Json;

using GitLab.Client.Models.Requests;
using GitLab.Client.Serialization;

namespace GitLab.Client.Tests.Contracts;

public sealed class UpdateSidekiqConcurrencyLimitRequestSerializationTests
{
    [Fact]
    public void Serialize_WithNullLimit_KeepsTheRequiredProperty()
    {
        UpdateSidekiqConcurrencyLimitRequest request = new() { Limit = null };

        string json = JsonSerializer.Serialize(request, GitLabJsonContext.Default.UpdateSidekiqConcurrencyLimitRequest);

        Assert.Equal("""{"limit":null}""", json);
    }

    [Fact]
    public void Serialize_WithTtl_WritesBothMembers()
    {
        UpdateSidekiqConcurrencyLimitRequest request = new() { Limit = 12, Ttl = 3600 };

        string json = JsonSerializer.Serialize(request, GitLabJsonContext.Default.UpdateSidekiqConcurrencyLimitRequest);

        Assert.Equal("""{"limit":12,"ttl":3600}""", json);
    }
}
