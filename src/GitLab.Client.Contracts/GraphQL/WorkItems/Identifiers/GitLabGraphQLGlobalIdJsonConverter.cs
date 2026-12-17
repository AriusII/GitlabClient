namespace GitLab.Client.GraphQL.WorkItems.Identifiers;

/// <summary>Serializes <see cref="GitLabGraphQlGlobalId" /> as GitLab's scalar GraphQL ID string.</summary>
internal sealed class GitLabGraphQlGlobalIdJsonConverter : JsonConverter<GitLabGraphQlGlobalId>
{
    public override GitLabGraphQlGlobalId Read(ref Utf8JsonReader reader, Type typeToConvert,
        JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException("A GitLab GraphQL global ID must be a JSON string.");
        }

        return reader.GetString() is { Length: > 0 } value
            ? new GitLabGraphQlGlobalId(value)
            : throw new JsonException("A GitLab GraphQL global ID cannot be empty.");
    }

    public override void Write(Utf8JsonWriter writer, GitLabGraphQlGlobalId value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(value);
        writer.WriteStringValue(value.Value);
    }
}