using System.Text.Json.Serialization;

namespace GitLab.Client.Tests.Infrastructure.Http;

[JsonConverter(typeof(JsonStringEnumConverter<FormTransportMode>))]
internal enum FormTransportMode
{
    [JsonStringEnumMemberName("ready-for-review")]
    ReadyForReview
}