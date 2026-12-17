using System.Text.Json;

using GitLab.Client.Models.Requests;
using GitLab.Client.Serialization;

namespace GitLab.Client.Tests.Contracts;

public sealed class OrbitRequestSerializationTests
{
    [Fact]
    public void SerializeOrbitQuery_WithNullQuery_KeepsTheRequiredProperty()
    {
        OrbitQueryRequest request = new() { Query = null };

        string json = JsonSerializer.Serialize(request, GitLabJsonContext.Default.OrbitQueryRequest);

        Assert.Equal("""{"query":null}""", json);
    }

    [Fact]
    public void SerializeOrbitContext_WithNullTokens_KeepsTheRequiredProperty()
    {
        OrbitContextRequest request = new() { Tokens = null };

        string json = JsonSerializer.Serialize(request, GitLabJsonContext.Default.OrbitContextRequest);

        Assert.Equal("""{"tokens":null}""", json);
    }
}
