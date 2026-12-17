using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace GitLab.Client.Infrastructure.Http;

/// <summary>
///     Projects the JSON representation already defined by a source-generated context onto GitLab's bracketed
///     HTML-form convention. Serializing to <see cref="JsonElement" /> is intentional: it preserves each DTO's
///     JSON property names, enum wire values, dates and null-ignore policy without any reflection or separate
///     form-specific model metadata.
/// </summary>
internal static class GitLabFormFields
{
    /// <summary>
    ///     Produces an ordinally ordered, immutable-to-callers view of form fields. JSON nulls and empty
    ///     objects/arrays have no scalar form representation and are therefore omitted; a present scalar empty
    ///     string remains a field with an empty value.
    /// </summary>
    internal static IReadOnlyDictionary<string, string> FromRequest<TRequest>(TRequest request,
        JsonTypeInfo<TRequest> requestTypeInfo)
    {
        ArgumentNullException.ThrowIfNull(requestTypeInfo);

        JsonElement root = JsonSerializer.SerializeToElement(request, requestTypeInfo);
        if (root.ValueKind is not JsonValueKind.Object)
        {
            throw new ArgumentException("A GitLab form request must serialize to a JSON object.", nameof(request));
        }

        SortedDictionary<string, string> fields = new(StringComparer.Ordinal);
        AddObject(fields, root, null);
        return fields;
    }

    private static void AddObject(SortedDictionary<string, string> fields, JsonElement value, string? prefix)
    {
        foreach (JsonProperty property in value.EnumerateObject())
        {
            AddValue(fields, property.Value, AppendKey(prefix, property.Name));
        }
    }

    private static void AddValue(SortedDictionary<string, string> fields, JsonElement value, string key)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                AddObject(fields, value, key);
                break;

            case JsonValueKind.Array:
                {
                    int index = 0;
                    foreach (JsonElement item in value.EnumerateArray())
                    {
                        AddValue(fields, item, AppendKey(key, index.ToString(CultureInfo.InvariantCulture)));
                        index++;
                    }

                    break;
                }

            case JsonValueKind.String:
                fields.Add(key, value.GetString() ?? string.Empty);
                break;

            case JsonValueKind.Number:
            case JsonValueKind.True:
            case JsonValueKind.False:
                fields.Add(key, value.GetRawText());
                break;

            case JsonValueKind.Null:
            case JsonValueKind.Undefined:
                break;

            default:
                throw new InvalidOperationException($"Unsupported JSON value kind '{value.ValueKind}'.");
        }
    }

    private static string AppendKey(string? prefix, string name)
    {
        return prefix is null ? name : string.Concat(prefix, "[", name, "]");
    }
}