using System.Text.Json.Serialization;

namespace GitLab.Client.Tests.Contracts.Groups;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(UpdateGroupRequest))]
internal sealed partial class UpdateGroupRequestTestJsonContext : JsonSerializerContext;