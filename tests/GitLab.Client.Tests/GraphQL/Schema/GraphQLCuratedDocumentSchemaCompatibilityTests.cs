using System.Text.Json;

using GitLab.Client.Endpoints;

namespace GitLab.Client.Tests.GraphQL.Schema;

public sealed class GraphQLCuratedDocumentSchemaCompatibilityTests
{
    private const string FullSchemaSha256 = "8f4af6f75521409f002fdfe2599638e7686113760eda87d7b66b2c1549bddebc";
    private const string NoDeprecatedSchemaSha256 = "8645895fc48cc5d404fbd29233d27017374e4002ff44b4e27348e20e3dda7111";
    private static readonly HashSet<string> NoDeprecatedLegacyOperationExceptions = new(StringComparer.Ordinal)
    {
        "GetWorkItemById",
        "CreateWorkItem",
        "UpdateWorkItem",
        "DeleteWorkItem"
    };

    [Fact]
    public void CuratedWorkItemDocuments_AreCompatibleWithPinnedFullAndNoDeprecatedSchemas()
    {
        SchemaIndex full = LoadSchemaIndex("schema-index-full.json");
        SchemaIndex noDeprecated = LoadSchemaIndex("schema-index-no-deprecated.json");

        Assert.Equal(FullSchemaSha256, full.SourceSha256);
        Assert.Equal(NoDeprecatedSchemaSha256, noDeprecated.SourceSha256);

        foreach ((string documentName, string document) in GraphQLClient.CuratedSchemaDocuments)
        {
            IReadOnlyList<OperationDefinitionNode> operations = DocumentParser.Parse(document);
            Assert.NotEmpty(operations);

            ValidateAgainstSchema(full, operations, documentName, requireNonDeprecatedFields: false);
            ValidateAgainstSchema(noDeprecated, operations, documentName, requireNonDeprecatedFields: true);
        }
    }

    private static void ValidateAgainstSchema(
        SchemaIndex schema,
        IReadOnlyList<OperationDefinitionNode> operations,
        string documentName,
        bool requireNonDeprecatedFields)
    {
        foreach (OperationDefinitionNode operation in operations)
        {
            if (requireNonDeprecatedFields && operation.Name is { } operationName &&
                NoDeprecatedLegacyOperationExceptions.Contains(operationName))
            {
                continue;
            }

            string? rootTypeName = operation.Kind switch
            {
                OperationKind.Query => schema.QueryType,
                OperationKind.Mutation => schema.MutationType,
                OperationKind.Subscription => schema.SubscriptionType,
                _ => throw new InvalidOperationException($"Unknown operation kind '{operation.Kind}'.")
            };

            Assert.False(string.IsNullOrEmpty(rootTypeName), $"{documentName}/{operation.Name}: missing root type for {operation.Kind}.");
            ValidateSelectionSet(schema, rootTypeName!, operation.Selections, documentName, requireNonDeprecatedFields);
        }
    }

    private static void ValidateSelectionSet(
        SchemaIndex schema,
        string parentTypeName,
        IReadOnlyList<SelectionNode> selections,
        string documentName,
        bool requireNonDeprecatedFields)
    {
        SchemaType parentType = schema.GetType(parentTypeName);
        foreach (SelectionNode selection in selections)
        {
            if (selection is InlineFragmentNode inlineFragment)
            {
                string fragmentTypeName = inlineFragment.TypeCondition;
                SchemaType fragmentType = schema.GetType(fragmentTypeName);
                Assert.True(
                    IsCompatibleType(parentType, fragmentTypeName),
                    $"{documentName}: inline fragment type '{fragmentTypeName}' is incompatible with '{parentTypeName}'.");
                ValidateSelectionSet(
                    schema,
                    fragmentType.Name,
                    inlineFragment.Selections,
                    documentName,
                    requireNonDeprecatedFields);
                continue;
            }

            FieldNode field = (FieldNode)selection;
            if (string.Equals(field.Name, "__typename", StringComparison.Ordinal))
            {
                continue;
            }

            SchemaField schemaField = parentType.GetField(field.Name);

            if (requireNonDeprecatedFields)
            {
                Assert.False(schemaField.Deprecated,
                    $"{documentName}: field '{parentTypeName}.{field.Name}' is deprecated.");
            }

            foreach (string argumentName in field.Arguments)
            {
                Assert.True(schemaField.Arguments.ContainsKey(argumentName),
                    $"{documentName}: field '{parentTypeName}.{field.Name}' does not define argument '{argumentName}'.");
            }

            if (field.Selections.Count > 0)
            {
                Assert.False(string.IsNullOrEmpty(schemaField.ReturnType),
                    $"{documentName}: field '{parentTypeName}.{field.Name}' has no return type.");
                ValidateSelectionSet(
                    schema,
                    schemaField.ReturnType!,
                    field.Selections,
                    documentName,
                    requireNonDeprecatedFields);
            }
        }
    }

    private static bool IsCompatibleType(SchemaType parentType, string fragmentTypeName)
    {
        if (string.Equals(parentType.Name, fragmentTypeName, StringComparison.Ordinal))
        {
            return true;
        }

        if (parentType.PossibleTypes.Contains(fragmentTypeName))
        {
            return true;
        }

        return parentType.Interfaces.Contains(fragmentTypeName);
    }

    private static SchemaIndex LoadSchemaIndex(string fileName)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "GraphQL", "Schema", "v19.6.4", fileName);
        using FileStream stream = File.OpenRead(path);
        using JsonDocument document = JsonDocument.Parse(stream);
        JsonElement root = document.RootElement;

        Dictionary<string, SchemaType> types = new(StringComparer.Ordinal);
        foreach ((string typeName, JsonElement typeNode) in root.GetProperty("types").EnumerateObject()
                     .Select(static property => (property.Name, property.Value)))
        {
            Dictionary<string, SchemaField> fields = new(StringComparer.Ordinal);
            if (typeNode.TryGetProperty("fields", out JsonElement fieldsNode))
            {
                foreach ((string fieldName, JsonElement fieldNode) in fieldsNode.EnumerateObject()
                             .Select(static property => (property.Name, property.Value)))
                {
                    Dictionary<string, SchemaArgument> arguments = new(StringComparer.Ordinal);
                    if (fieldNode.TryGetProperty("args", out JsonElement argsNode))
                    {
                        foreach ((string argumentName, JsonElement argumentNode) in argsNode.EnumerateObject()
                                     .Select(static property => (property.Name, property.Value)))
                        {
                            arguments[argumentName] = new SchemaArgument(
                                argumentNode.GetProperty("type").GetString(),
                                argumentNode.GetProperty("deprecated").GetBoolean());
                        }
                    }

                    fields[fieldName] = new SchemaField(
                        fieldNode.GetProperty("type").GetString(),
                        fieldNode.GetProperty("deprecated").GetBoolean(),
                        arguments);
                }
            }

            HashSet<string> possibleTypes = new(StringComparer.Ordinal);
            if (typeNode.TryGetProperty("possibleTypes", out JsonElement possibleTypesNode))
            {
                foreach (JsonElement possibleType in possibleTypesNode.EnumerateArray())
                {
                    if (possibleType.GetString() is { } possibleTypeName)
                    {
                        possibleTypes.Add(possibleTypeName);
                    }
                }
            }

            HashSet<string> interfaces = new(StringComparer.Ordinal);
            if (typeNode.TryGetProperty("interfaces", out JsonElement interfacesNode))
            {
                foreach (JsonElement @interface in interfacesNode.EnumerateArray())
                {
                    if (@interface.GetString() is { } interfaceName)
                    {
                        interfaces.Add(interfaceName);
                    }
                }
            }

            types[typeName] = new SchemaType(
                typeName,
                typeNode.GetProperty("kind").GetString()!,
                fields,
                possibleTypes,
                interfaces);
        }

        return new SchemaIndex(
            root.GetProperty("sourceSha256").GetString()!,
            root.GetProperty("queryType").GetString()!,
            root.TryGetProperty("mutationType", out JsonElement mutationType) ? mutationType.GetString() : null,
            root.TryGetProperty("subscriptionType", out JsonElement subscriptionType)
                ? subscriptionType.GetString()
                : null,
            types);
    }

    private sealed record SchemaIndex(
        string SourceSha256,
        string QueryType,
        string? MutationType,
        string? SubscriptionType,
        IReadOnlyDictionary<string, SchemaType> Types)
    {
        public SchemaType GetType(string typeName)
        {
            return Types.TryGetValue(typeName, out SchemaType? type)
                ? type
                : throw new InvalidOperationException($"Type '{typeName}' not found in schema index.");
        }
    }

    private sealed record SchemaType(
        string Name,
        string Kind,
        IReadOnlyDictionary<string, SchemaField> Fields,
        IReadOnlySet<string> PossibleTypes,
        IReadOnlySet<string> Interfaces)
    {
        public SchemaField GetField(string fieldName)
        {
            return Fields.TryGetValue(fieldName, out SchemaField? field)
                ? field
                : throw new InvalidOperationException($"Field '{Name}.{fieldName}' not found in schema index.");
        }
    }

    private sealed record SchemaField(
        string? ReturnType,
        bool Deprecated,
        IReadOnlyDictionary<string, SchemaArgument> Arguments);

    private sealed record SchemaArgument(string? Type, bool Deprecated);

    private enum OperationKind
    {
        Query,
        Mutation,
        Subscription
    }

    private abstract record SelectionNode;

    private sealed record FieldNode(string Name, IReadOnlyList<string> Arguments, IReadOnlyList<SelectionNode> Selections)
        : SelectionNode;

    private sealed record InlineFragmentNode(string TypeCondition, IReadOnlyList<SelectionNode> Selections) : SelectionNode;

    private sealed record OperationDefinitionNode(OperationKind Kind, string? Name, IReadOnlyList<SelectionNode> Selections);

    private sealed class DocumentParser
    {
        private readonly string _document;
        private int _position;

        private DocumentParser(string document)
        {
            _document = document;
        }

        public static IReadOnlyList<OperationDefinitionNode> Parse(string document)
        {
            return new DocumentParser(document).ParseDocument();
        }

        private List<OperationDefinitionNode> ParseDocument()
        {
            List<OperationDefinitionNode> operations = [];

            while (TryPeek(out Token token))
            {
                OperationKind kind = token.Value switch
                {
                    "query" => OperationKind.Query,
                    "mutation" => OperationKind.Mutation,
                    "subscription" => OperationKind.Subscription,
                    _ => throw new InvalidOperationException($"Unsupported definition token '{token.Value}'.")
                };
                Read();

                string? name = null;
                if (TryPeekName(out Token nameToken))
                {
                    name = nameToken.Value;
                    Read();
                }

                if (TryPeekValue("("))
                {
                    SkipParenthesized();
                }

                operations.Add(new OperationDefinitionNode(kind, name, ParseSelectionSet()));
            }

            return operations;
        }

        private IReadOnlyList<SelectionNode> ParseSelectionSet()
        {
            Expect("{");
            List<SelectionNode> selections = [];
            while (!TryPeekValue("}"))
            {
                if (TryPeekValue("..."))
                {
                    Read(); // ...
                    Expect("on");
                    Token typeToken = ReadName();
                    selections.Add(new InlineFragmentNode(typeToken.Value, ParseSelectionSet()));
                    continue;
                }

                Token first = ReadName();
                string fieldName = first.Value;
                if (TryPeekValue(":"))
                {
                    Read();
                    fieldName = ReadName().Value;
                }

                List<string> arguments = [];
                if (TryPeekValue("("))
                {
                    arguments = ParseArguments();
                }

                IReadOnlyList<SelectionNode> nested = [];
                if (TryPeekValue("{"))
                {
                    nested = ParseSelectionSet();
                }

                selections.Add(new FieldNode(fieldName, arguments, nested));
            }

            Expect("}");
            return selections;
        }

        private List<string> ParseArguments()
        {
            Expect("(");
            List<string> arguments = [];
            while (!TryPeekValue(")"))
            {
                Token argumentName = ReadName();
                arguments.Add(argumentName.Value);
                Expect(":");
                SkipValueExpression();
                if (TryPeekValue(","))
                {
                    Read();
                }
            }

            Expect(")");
            return arguments;
        }

        private void SkipValueExpression()
        {
            if (TryPeekValue("["))
            {
                SkipDelimited("[", "]");
                return;
            }

            if (TryPeekValue("{"))
            {
                SkipDelimited("{", "}");
                return;
            }

            if (TryPeekValue("$"))
            {
                Read();
                ReadName();
                return;
            }

            Read();
        }

        private void SkipDelimited(string open, string close)
        {
            Expect(open);
            int depth = 1;
            while (depth > 0)
            {
                Token token = Read();
                if (token.Value == open)
                {
                    depth++;
                }
                else if (token.Value == close)
                {
                    depth--;
                }
            }
        }

        private void SkipParenthesized()
        {
            SkipDelimited("(", ")");
        }

        private Token ReadName()
        {
            if (!TryPeekName(out Token token))
            {
                throw new InvalidOperationException($"Expected name at position {_position}.");
            }

            return Read();
        }

        private void Expect(string value)
        {
            Token token = Read();
            if (!string.Equals(token.Value, value, StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Expected '{value}', got '{token.Value}'.");
            }
        }

        private Token Read()
        {
            if (!TryPeek(out Token token))
            {
                throw new InvalidOperationException("Unexpected end of document.");
            }

            _position = token.End;
            return token;
        }

        private bool TryPeekName(out Token token)
        {
            if (TryPeek(out token))
            {
                return token.Kind == TokenKind.Name;
            }

            return false;
        }

        private bool TryPeekValue(string value)
        {
            return TryPeek(out Token token) && string.Equals(token.Value, value, StringComparison.Ordinal);
        }

        private bool TryPeek(out Token token)
        {
            int index = _position;
            SkipIgnored(_document, ref index);
            if (index >= _document.Length)
            {
                token = default;
                return false;
            }

            char current = _document[index];
            if (char.IsLetter(current) || current == '_')
            {
                int start = index++;
                while (index < _document.Length)
                {
                    char c = _document[index];
                    if (!char.IsLetterOrDigit(c) && c != '_')
                    {
                        break;
                    }

                    index++;
                }

                token = new Token(TokenKind.Name, _document[start..index], start, index);
                return true;
            }

            if (current == '.' && index + 2 < _document.Length && _document[index + 1] == '.' &&
                _document[index + 2] == '.')
            {
                token = new Token(TokenKind.Punctuation, "...", index, index + 3);
                return true;
            }

            if ("(){}[]:,!$=".Contains(current))
            {
                token = new Token(TokenKind.Punctuation, current.ToString(), index, index + 1);
                return true;
            }

            throw new InvalidOperationException($"Unexpected GraphQL character '{current}' at position {index}.");
        }

        private static void SkipIgnored(string text, ref int index)
        {
            while (index < text.Length)
            {
                char current = text[index];
                if (char.IsWhiteSpace(current) || current == ',')
                {
                    index++;
                    continue;
                }

                if (current == '#')
                {
                    index++;
                    while (index < text.Length && text[index] != '\n' && text[index] != '\r')
                    {
                        index++;
                    }

                    continue;
                }

                break;
            }
        }
    }

    private readonly record struct Token(TokenKind Kind, string Value, int Start, int End);

    private enum TokenKind
    {
        Name,
        Punctuation
    }
}
