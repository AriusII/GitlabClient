using System.Text.Json.Serialization;

namespace GitLab.Client.Tests.Infrastructure.Http;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(FormTransportRequest))]
internal sealed partial class FormTransportJsonContext : JsonSerializerContext;