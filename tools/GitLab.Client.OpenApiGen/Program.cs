namespace GitLab.Client.OpenApiGen;

/// <summary>
///     Produces and verifies the deterministic OpenAPI operation manifest, and verifies pinned
///     REST/GraphQL contract provenance for GitLab 19.6.4.
/// </summary>
internal static class Program
{
    private const int ManifestSchemaVersion = 3;
    private const int CoverageLedgerSchemaVersion = 1;
    private const int GraphQlInventorySchemaVersion = 1;

    private const string DefaultUnmappedReason =
        "No explicit source-verified client mapping is recorded in OperationCoverageLedger.json.";

    private static readonly HttpClient HttpClient = new();

    public static int Main(string[] args)
    {
        try
        {
            Command command = Command.Parse(args);

            return command.Kind switch
            {
                CommandKind.ManifestWrite => ExecuteManifest(command, CommandMode.Write),
                CommandKind.ManifestVerify => ExecuteManifest(command, CommandMode.Verify),
                CommandKind.VerifyContracts => VerifyContracts(command),
                _ => throw new InvalidOperationException($"Unsupported command '{command.Kind}'.")
            };
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or JsonException)
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
    }

    private static int ExecuteManifest(Command command, CommandMode mode)
    {
        Manifest manifest = BuildManifest(command.OpenApiPath, command.LedgerPath, command.ClientSourceRoot);
        byte[] output = Serialize(manifest);

        if (mode == CommandMode.Verify)
        {
            return VerifyManifest(command.OutputPath, output, manifest);
        }

        Write(command.OutputPath, output);
        Console.WriteLine(
            $"Wrote {manifest.OperationCount} operations from GitLab {manifest.SpecVersion} to '{command.OutputPath}'.");
        return 0;
    }

    private static int VerifyContracts(Command command)
    {
        ContractProvenance provenance = ReadContractProvenance(command.ProvenancePath);
        GraphQlSemanticInventory inventory = ReadGraphQlInventory(command.GraphQlInventoryPath);
        if (inventory.SchemaVersion != GraphQlInventorySchemaVersion)
        {
            throw new JsonException(
                $"GraphQL semantic inventory '{command.GraphQlInventoryPath}' has schema version {inventory.SchemaVersion}; expected {GraphQlInventorySchemaVersion}.");
        }
        if (!string.Equals(inventory.GitLabTag, provenance.GitLabTag, StringComparison.Ordinal))
        {
            throw new JsonException(
                $"GraphQL semantic inventory '{command.GraphQlInventoryPath}' is for GitLab tag '{inventory.GitLabTag}', but pinned provenance is '{provenance.GitLabTag}'.");
        }
        if (!string.Equals(inventory.GitLabCommit, provenance.GitLabCommit, StringComparison.OrdinalIgnoreCase))
        {
            throw new JsonException(
                $"GraphQL semantic inventory '{command.GraphQlInventoryPath}' is for GitLab commit '{inventory.GitLabCommit}', but pinned provenance is '{provenance.GitLabCommit}'.");
        }

        string contractsRoot = Path.GetDirectoryName(command.ProvenancePath)
                               ?? throw new ArgumentException(
                                   $"Cannot resolve the contracts root from '{command.ProvenancePath}'.");
        string openApiPath = Path.GetFullPath(Path.Combine(contractsRoot, provenance.Rest.RelativePath));
        VerifyFile(openApiPath, provenance.Rest.Sha256, provenance.Rest.SizeBytes, "REST OpenAPI contract");
        OpenApiCatalog restCatalog = ParseOpenApiCatalog(openApiPath);
        VerifyOpenApiMetadata(restCatalog, provenance.Rest, openApiPath);

        byte[] fullGraphQl = GetGraphQlPayload(
            command.LocalGraphQlFullPath,
            provenance.GraphQl.Full.SourceUrl,
            "GraphQL full introspection");
        byte[] noDeprecatedGraphQl = GetGraphQlPayload(
            command.LocalGraphQlNoDeprecatedPath,
            provenance.GraphQl.NoDeprecated.SourceUrl,
            "GraphQL no-deprecated introspection");
        VerifyBytes(fullGraphQl, provenance.GraphQl.Full.Sha256, provenance.GraphQl.Full.SizeBytes,
            "GraphQL full introspection");
        VerifyBytes(noDeprecatedGraphQl, provenance.GraphQl.NoDeprecated.Sha256,
            provenance.GraphQl.NoDeprecated.SizeBytes,
            "GraphQL no-deprecated introspection");

        GraphQlSchemaSummary fullSummary = ParseGraphQlSchemaSummary(fullGraphQl, "full GraphQL introspection");
        GraphQlSchemaSummary noDeprecatedSummary = ParseGraphQlSchemaSummary(noDeprecatedGraphQl,
            "no-deprecated GraphQL introspection");
        VerifyGraphQlInventory(inventory, fullSummary, noDeprecatedSummary);

        Console.WriteLine(
            $"Verified pinned GitLab contracts {provenance.GitLabTag} ({provenance.GitLabCommit[..8]}): REST {restCatalog.OperationCount} operations; GraphQL full {fullSummary.TypeCount} types, no-deprecated {noDeprecatedSummary.TypeCount} types.");
        return 0;
    }

    private static Manifest BuildManifest(string openApiPath, string ledgerPath, string clientSourceRoot)
    {
        OpenApiCatalog catalog = ParseOpenApiCatalog(openApiPath);
        CoverageLedger ledger =
            LoadCoverageLedger(ledgerPath, catalog.SpecVersion, clientSourceRoot, catalog.Operations);
        Dictionary<string, CoverageEntry> coverageByOperation = ledger.Entries.ToDictionary(
            static entry => entry.OperationId,
            StringComparer.Ordinal);

        int mappedOperationCount = 0;
        int excludedOperationCount = 0;
        List<Operation> operations = [with(catalog.Operations.Count)];
        foreach (Operation operation in catalog.Operations)
        {
            if (coverageByOperation.TryGetValue(operation.OperationId, out CoverageEntry? entry))
            {
                Coverage coverage = entry.ToManifestCoverage();
                if (entry.State == CoverageState.Mapped)
                {
                    mappedOperationCount++;
                }
                else
                {
                    excludedOperationCount++;
                }

                operations.Add(operation with { Coverage = coverage });
            }
            else
            {
                operations.Add(operation with { Coverage = Coverage.Unmapped(DefaultUnmappedReason) });
            }
        }

        return new Manifest(
            ManifestSchemaVersion,
            catalog.SpecVersion,
            operations.Count,
            ComputeFileHash(openApiPath),
            new CoverageSummary(
                CoverageLedgerSchemaVersion,
                mappedOperationCount,
                excludedOperationCount,
                operations.Count - mappedOperationCount - excludedOperationCount,
                DefaultUnmappedReason),
            operations);
    }

    private static OpenApiCatalog ParseOpenApiCatalog(string openApiPath)
    {
        if (!File.Exists(openApiPath))
        {
            throw new ArgumentException(
                $"OpenAPI specification '{openApiPath}' does not exist. Supply --openapi with the pinned GitLab specification.");
        }

        using StreamReader reader = File.OpenText(openApiPath);
        YamlStream stream = [];
        stream.Load(reader);
        if (stream.Documents.Count == 0 || stream.Documents[0].RootNode is not YamlMappingNode root)
        {
            throw new JsonException($"OpenAPI specification '{openApiPath}' is empty or malformed.");
        }

        YamlMappingNode info = RequiredMapping(root, "info", openApiPath);
        string specVersion = RequiredScalar(info, "version", openApiPath);
        YamlMappingNode paths = RequiredMapping(root, "paths", openApiPath);

        HashSet<string> operationIds = [with(StringComparer.Ordinal)];
        List<Operation> operations = [];

        foreach ((string openApiPathKey, YamlMappingNode pathNode) in EnumerateSortedMappings(paths))
        {
            foreach ((string methodKey, YamlNode methodNode) in EnumerateSortedMappings(pathNode))
            {
                if (!IsHttpMethod(methodKey))
                {
                    continue;
                }

                if (methodNode is not YamlMappingNode methodMapping)
                {
                    throw new JsonException($"OpenAPI path '{openApiPathKey}' method '{methodKey}' is not an object.");
                }

                string operationId = RequiredScalar(methodMapping, "operationId", openApiPath);
                if (!operationIds.Add(operationId))
                {
                    throw new JsonException($"Duplicate OpenAPI operationId '{operationId}'.");
                }

                string tag = ExtractTag(methodMapping);
                bool deprecated = OptionalBoolean(methodMapping, "deprecated");
                bool proseDeprecated = ContainsDeprecatedLanguage(methodMapping);
                bool hasRequestBody = TryFindRequestSchema(methodMapping, out YamlNode? requestSchema);
                bool hasResponseBody = TryFindResponseSchema(methodMapping, out YamlNode? responseSchema);

                operations.Add(new Operation(
                    operationId,
                    tag,
                    methodKey.ToUpperInvariant(),
                    openApiPathKey,
                    deprecated,
                    proseDeprecated,
                    hasRequestBody,
                    hasResponseBody,
                    hasRequestBody ? GetSchemaReferences(requestSchema!) : [],
                    hasResponseBody ? GetSchemaReferences(responseSchema!) : [],
                    null));
            }
        }

        operations.Sort(static (left, right) => string.CompareOrdinal(left.OperationId, right.OperationId));
        return new OpenApiCatalog(specVersion, operations);
    }

    private static CoverageLedger LoadCoverageLedger(string ledgerPath, string specVersion, string clientSourceRoot,
        IReadOnlyList<Operation> operations)
    {
        if (!File.Exists(ledgerPath))
        {
            throw new ArgumentException(
                $"OpenAPI coverage ledger '{ledgerPath}' is missing. Add an explicit ledger before generating the manifest.");
        }

        using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(ledgerPath));
        JsonElement root = document.RootElement;
        EnsureObject(root, ledgerPath);
        EnsureOnlyProperties(root, ledgerPath, "schemaVersion", "specVersion", "entries");
        int schemaVersion = RequiredInt32(root, "schemaVersion", ledgerPath);
        if (schemaVersion != CoverageLedgerSchemaVersion)
        {
            throw new JsonException(
                $"OpenAPI coverage ledger '{ledgerPath}' has schema version {schemaVersion}; expected {CoverageLedgerSchemaVersion}.");
        }

        string ledgerSpecVersion = RequiredString(root, "specVersion", ledgerPath);
        if (!string.Equals(ledgerSpecVersion, specVersion, StringComparison.Ordinal))
        {
            throw new JsonException(
                $"OpenAPI coverage ledger '{ledgerPath}' targets GitLab {ledgerSpecVersion}, but the OpenAPI specification targets GitLab {specVersion}.");
        }

        Dictionary<string, Operation> operationsById = operations.ToDictionary(
            static operation => operation.OperationId,
            StringComparer.Ordinal);
        HashSet<string> recordedOperationIds = [with(StringComparer.Ordinal)];
        List<CoverageEntry> entries = [];
        int entryIndex = 0;
        foreach (JsonElement element in RequiredArray(root, "entries", ledgerPath).EnumerateArray())
        {
            string entryPath = $"{ledgerPath} entries[{entryIndex++}]";
            CoverageEntry entry = ParseCoverageEntry(element, entryPath);
            if (!operationsById.TryGetValue(entry.OperationId, out Operation operation))
            {
                throw new JsonException($"{entryPath} references unknown OpenAPI operationId '{entry.OperationId}'.");
            }

            if (!recordedOperationIds.Add(entry.OperationId))
            {
                throw new JsonException(
                    $"OpenAPI coverage ledger contains duplicate operationId '{entry.OperationId}'.");
            }

            if (entry.State == CoverageState.Mapped)
            {
                ValidateMappedEntry(entry, operation, clientSourceRoot, entryPath);
            }

            entries.Add(entry);
        }

        return new CoverageLedger(entries);
    }

    private static CoverageEntry ParseCoverageEntry(JsonElement element, string entryPath)
    {
        EnsureObject(element, entryPath);
        string stateName = RequiredString(element, "state", entryPath);
        string operationId = RequiredString(element, "operationId", entryPath);
        string reason = RequiredString(element, "reason", entryPath);

        return stateName switch
        {
            "mapped" => ParseMappedCoverageEntry(element, entryPath, operationId, reason),
            "excluded" => ParseExcludedCoverageEntry(element, entryPath, operationId, reason),
            _ => throw new JsonException($"{entryPath} has unsupported coverage state '{stateName}'.")
        };
    }

    private static CoverageEntry ParseMappedCoverageEntry(JsonElement element, string entryPath, string operationId,
        string reason)
    {
        EnsureOnlyProperties(element, entryPath, "operationId", "state", "reason", "clientInterface", "endpointType",
            "transportCall", "routeSegments", "methods");
        return new CoverageEntry(
            operationId,
            CoverageState.Mapped,
            reason,
            RequiredIdentifier(element, "clientInterface", entryPath),
            RequiredIdentifier(element, "endpointType", entryPath),
            RequiredIdentifier(element, "transportCall", entryPath),
            RequiredRouteSegments(element, entryPath),
            RequiredCoverageMethods(element, entryPath));
    }

    private static CoverageEntry ParseExcludedCoverageEntry(JsonElement element, string entryPath, string operationId,
        string reason)
    {
        EnsureOnlyProperties(element, entryPath, "operationId", "state", "reason");
        return new CoverageEntry(operationId, CoverageState.Excluded, reason, null, null, null, [], []);
    }

    private static List<string> RequiredRouteSegments(JsonElement element, string entryPath)
    {
        JsonElement segments = RequiredArray(element, "routeSegments", entryPath);
        if (segments.GetArrayLength() == 0)
        {
            throw new JsonException($"{entryPath} has no route segments.");
        }

        List<string> values = [];
        int index = 0;
        foreach (JsonElement segment in segments.EnumerateArray())
        {
            if (segment.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(segment.GetString()))
            {
                throw new JsonException($"{entryPath} routeSegments[{index}] must be a non-empty string.");
            }

            string value = segment.GetString()!;
            if (value.Contains('/', StringComparison.Ordinal) || value.Contains('{', StringComparison.Ordinal) ||
                value.Contains('}', StringComparison.Ordinal))
            {
                throw new JsonException(
                    $"{entryPath} routeSegments[{index}] must be one fully literal route segment, not '{value}'.");
            }

            values.Add(value);
            index++;
        }

        return values;
    }

    private static List<CoverageMethod> RequiredCoverageMethods(JsonElement element, string entryPath)
    {
        JsonElement methods = RequiredArray(element, "methods", entryPath);
        if (methods.GetArrayLength() == 0)
        {
            throw new JsonException($"{entryPath} has no client methods.");
        }

        HashSet<string> clientMethods = [with(StringComparer.Ordinal)];
        HashSet<string> endpointMethods = [with(StringComparer.Ordinal)];
        List<CoverageMethod> values = [];
        int index = 0;
        foreach (JsonElement method in methods.EnumerateArray())
        {
            string methodPath = $"{entryPath} methods[{index++}]";
            EnsureObject(method, methodPath);
            EnsureOnlyProperties(method, methodPath, "clientMethod", "endpointMethod");
            string clientMethod = RequiredIdentifier(method, "clientMethod", methodPath);
            string endpointMethod = RequiredIdentifier(method, "endpointMethod", methodPath);
            if (!clientMethods.Add(clientMethod))
            {
                throw new JsonException($"{methodPath} repeats client method '{clientMethod}'.");
            }

            if (!endpointMethods.Add(endpointMethod))
            {
                throw new JsonException($"{methodPath} repeats endpoint method '{endpointMethod}'.");
            }

            values.Add(new CoverageMethod(clientMethod, endpointMethod));
        }

        return values;
    }

    private static void ValidateMappedEntry(CoverageEntry entry, Operation operation, string clientSourceRoot,
        string entryPath)
    {
        ArgumentNullException.ThrowIfNull(entry.ClientInterface);
        ArgumentNullException.ThrowIfNull(entry.EndpointType);
        ArgumentNullException.ThrowIfNull(entry.TransportCall);
        if (!IsExpectedTransportCall(operation.Method, entry.TransportCall))
        {
            throw new JsonException(
                $"{entryPath} transport '{entry.TransportCall}' cannot issue {operation.Method} for '{operation.OperationId}'.");
        }

        string expectedPath = "/api/v4/" + string.Join('/', entry.RouteSegments);
        if (!string.Equals(operation.Path, expectedPath, StringComparison.Ordinal))
        {
            throw new JsonException(
                $"{entryPath} literal route '{expectedPath}' does not match OpenAPI path '{operation.Path}'.");
        }

        string interfacePath = Path.Combine(clientSourceRoot, "Abstractions", entry.ClientInterface + ".cs");
        string endpointPath = Path.Combine(clientSourceRoot, "Endpoints", entry.EndpointType + ".cs");
        string interfaceSource = ReadSourceFile(interfacePath, entryPath);
        string endpointSource = ReadSourceFile(endpointPath, entryPath);
        RequireTypeDeclaration(interfaceSource, "interface", entry.ClientInterface, interfacePath, entryPath);
        RequireTypeDeclaration(endpointSource, "class", entry.EndpointType, endpointPath, entryPath);
        if (!endpointSource.Contains(": " + entry.ClientInterface, StringComparison.Ordinal))
        {
            throw new JsonException(
                $"{entryPath} endpoint '{entry.EndpointType}' does not implement '{entry.ClientInterface}'.");
        }

        string expectedRouteExpression = BuildRouteExpression(entry.RouteSegments);
        foreach (CoverageMethod method in entry.Methods)
        {
            if (!ContainsMethodDeclaration(interfaceSource, method.ClientMethod))
            {
                throw new JsonException(
                    $"{entryPath} client method '{entry.ClientInterface}.{method.ClientMethod}' is not declared in '{interfacePath}'.");
            }

            string endpointMethodBody =
                ExtractMethodBody(endpointSource, method.EndpointMethod, endpointPath, entryPath);
            string normalizedMethodBody = RemoveWhitespace(endpointMethodBody);
            if (!normalizedMethodBody.Contains("connection." + entry.TransportCall + "(", StringComparison.Ordinal))
            {
                throw new JsonException(
                    $"{entryPath} endpoint method '{entry.EndpointType}.{method.EndpointMethod}' does not call connection.{entry.TransportCall}.");
            }

            if (!ContainsExpectedLiteralRoute(normalizedMethodBody, expectedRouteExpression))
            {
                throw new JsonException(
                    $"{entryPath} endpoint method '{entry.EndpointType}.{method.EndpointMethod}' does not contain the expected fully literal route expression.");
            }
        }
    }

    private static ContractProvenance ReadContractProvenance(string provenancePath)
    {
        if (!File.Exists(provenancePath))
        {
            throw new ArgumentException($"Contract provenance file '{provenancePath}' does not exist.");
        }

        using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(provenancePath));
        JsonElement root = document.RootElement;
        EnsureOnlyProperties(root, provenancePath, "schemaVersion", "gitLabTag", "gitLabCommit", "rest", "graphql");
        int schemaVersion = RequiredInt32(root, "schemaVersion", provenancePath);
        if (schemaVersion != 1)
        {
            throw new JsonException(
                $"Contract provenance '{provenancePath}' has schema version {schemaVersion}; expected 1.");
        }

        string gitLabTag = RequiredString(root, "gitLabTag", provenancePath);
        string gitLabCommit = RequiredString(root, "gitLabCommit", provenancePath);

        JsonElement restElement = RequiredObject(root, "rest", provenancePath);
        EnsureOnlyProperties(restElement, provenancePath + " rest", "specVersion", "sourceUrl", "relativePath",
            "sha256",
            "sizeBytes", "operationCount", "uniqueOperationIdCount", "uniqueRouteCount");
        RestProvenance rest = new(
            RequiredString(restElement, "specVersion", provenancePath),
            RequiredString(restElement, "sourceUrl", provenancePath),
            RequiredString(restElement, "relativePath", provenancePath),
            RequiredString(restElement, "sha256", provenancePath),
            RequiredInt64(restElement, "sizeBytes", provenancePath),
            RequiredInt32(restElement, "operationCount", provenancePath),
            RequiredInt32(restElement, "uniqueOperationIdCount", provenancePath),
            RequiredInt32(restElement, "uniqueRouteCount", provenancePath));

        JsonElement graphQlElement = RequiredObject(root, "graphql", provenancePath);
        EnsureOnlyProperties(graphQlElement, provenancePath + " graphql", "full", "noDeprecated");
        GraphQlSourceProvenance full = ReadGraphQlSourceProvenance(
            RequiredObject(graphQlElement, "full", provenancePath),
            provenancePath + " graphql.full");
        GraphQlSourceProvenance noDeprecated =
            ReadGraphQlSourceProvenance(RequiredObject(graphQlElement, "noDeprecated", provenancePath),
                provenancePath + " graphql.noDeprecated");

        return new ContractProvenance(gitLabTag, gitLabCommit, rest, new GraphQlProvenance(full, noDeprecated));
    }

    private static GraphQlSourceProvenance ReadGraphQlSourceProvenance(JsonElement element, string path)
    {
        EnsureOnlyProperties(element, path, "sourceUrl", "sha256", "sizeBytes");
        return new GraphQlSourceProvenance(
            RequiredString(element, "sourceUrl", path),
            RequiredString(element, "sha256", path),
            RequiredInt64(element, "sizeBytes", path));
    }

    private static GraphQlSemanticInventory ReadGraphQlInventory(string inventoryPath)
    {
        if (!File.Exists(inventoryPath))
        {
            throw new ArgumentException($"GraphQL semantic inventory file '{inventoryPath}' does not exist.");
        }

        using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(inventoryPath));
        JsonElement root = document.RootElement;
        EnsureOnlyProperties(root, inventoryPath, "schemaVersion", "gitLabTag", "gitLabCommit", "full", "noDeprecated",
            "compatibility");

        GraphQlInventoryEntry full = ReadGraphQlInventoryEntry(RequiredObject(root, "full", inventoryPath),
            inventoryPath + " full");
        GraphQlInventoryEntry noDeprecated = ReadGraphQlInventoryEntry(
            RequiredObject(root, "noDeprecated", inventoryPath),
            inventoryPath + " noDeprecated");
        JsonElement compatibilityElement = RequiredObject(root, "compatibility", inventoryPath);
        EnsureOnlyProperties(compatibilityElement, inventoryPath + " compatibility",
            "noDeprecatedTypesMissingFromFull");

        return new GraphQlSemanticInventory(
            RequiredInt32(root, "schemaVersion", inventoryPath),
            RequiredString(root, "gitLabTag", inventoryPath),
            RequiredString(root, "gitLabCommit", inventoryPath),
            full,
            noDeprecated,
            RequiredInt32(compatibilityElement, "noDeprecatedTypesMissingFromFull", inventoryPath));
    }

    private static GraphQlInventoryEntry ReadGraphQlInventoryEntry(JsonElement element, string path)
    {
        EnsureOnlyProperties(element, path, "typeCount", "directiveCount", "queryType", "mutationType",
            "subscriptionType");
        return new GraphQlInventoryEntry(
            RequiredInt32(element, "typeCount", path),
            RequiredInt32(element, "directiveCount", path),
            RequiredString(element, "queryType", path),
            RequiredString(element, "mutationType", path),
            RequiredString(element, "subscriptionType", path));
    }

    private static byte[] GetGraphQlPayload(string? localPath, string sourceUrl, string sourceLabel)
    {
        if (!string.IsNullOrWhiteSpace(localPath))
        {
            if (!File.Exists(localPath))
            {
                throw new ArgumentException($"{sourceLabel} local override '{localPath}' does not exist.");
            }

            return File.ReadAllBytes(localPath);
        }

        try
        {
            return HttpClient.GetByteArrayAsync(new Uri(sourceUrl, UriKind.Absolute)).GetAwaiter().GetResult();
        }
        catch (Exception exception)
        {
            throw new IOException($"Failed to download {sourceLabel} from '{sourceUrl}': {exception.Message}",
                exception);
        }
    }

    private static GraphQlSchemaSummary ParseGraphQlSchemaSummary(byte[] payload, string sourceLabel)
    {
        using JsonDocument document = JsonDocument.Parse(payload);
        if (!document.RootElement.TryGetProperty("data", out JsonElement data) ||
            !data.TryGetProperty("__schema", out JsonElement schema))
        {
            throw new JsonException($"{sourceLabel} does not contain data.__schema.");
        }

        List<GraphQlTypeShape> types = [];
        HashSet<string> names = [with(StringComparer.Ordinal)];
        foreach (JsonElement type in RequiredArray(schema, "types", sourceLabel).EnumerateArray())
        {
            string name = RequiredString(type, "name", sourceLabel);
            string kind = RequiredString(type, "kind", sourceLabel);
            HashSet<string> fields = CollectNames(type, "fields");
            HashSet<string> inputFields = CollectNames(type, "inputFields");
            HashSet<string> enumValues = CollectNames(type, "enumValues");
            types.Add(new GraphQlTypeShape(name, kind, fields, inputFields, enumValues));
            names.Add(name);
        }

        return new GraphQlSchemaSummary(
            types.Count,
            RequiredArray(schema, "directives", sourceLabel).GetArrayLength(),
            RequiredTypeName(schema, "queryType", sourceLabel),
            RequiredTypeName(schema, "mutationType", sourceLabel),
            RequiredTypeName(schema, "subscriptionType", sourceLabel),
            names,
            types.ToDictionary(static type => type.Name, static type => type, StringComparer.Ordinal));
    }

    private static void VerifyGraphQlInventory(GraphQlSemanticInventory inventory, GraphQlSchemaSummary full,
        GraphQlSchemaSummary noDeprecated)
    {
        VerifyGraphQlInventoryEntry(inventory.Full, full, "full");
        VerifyGraphQlInventoryEntry(inventory.NoDeprecated, noDeprecated, "noDeprecated");

        int missingTypeCount = 0;
        foreach ((string typeName, GraphQlTypeShape noDeprecatedType) in noDeprecated.TypeShapes)
        {
            if (!full.TypeShapes.TryGetValue(typeName, out GraphQlTypeShape? fullType))
            {
                missingTypeCount++;
                continue;
            }

            if (!string.Equals(noDeprecatedType.Kind, fullType.Kind, StringComparison.Ordinal))
            {
                throw new JsonException(
                    $"GraphQL no-deprecated type '{typeName}' kind '{noDeprecatedType.Kind}' does not match full kind '{fullType.Kind}'.");
            }

            EnsureSubset(noDeprecatedType.Fields, fullType.Fields,
                $"GraphQL no-deprecated type '{typeName}' fields");
            EnsureSubset(noDeprecatedType.InputFields, fullType.InputFields,
                $"GraphQL no-deprecated type '{typeName}' inputFields");
            EnsureSubset(noDeprecatedType.EnumValues, fullType.EnumValues,
                $"GraphQL no-deprecated type '{typeName}' enumValues");
        }

        if (missingTypeCount != inventory.NoDeprecatedTypesMissingFromFull)
        {
            throw new JsonException(
                $"GraphQL compatibility mismatch: noDeprecated types missing from full = {missingTypeCount}, expected {inventory.NoDeprecatedTypesMissingFromFull}.");
        }
    }

    private static void VerifyGraphQlInventoryEntry(GraphQlInventoryEntry expected, GraphQlSchemaSummary actual,
        string label)
    {
        if (expected.TypeCount != actual.TypeCount)
        {
            throw new JsonException(
                $"GraphQL {label} inventory mismatch: expected typeCount {expected.TypeCount}, found {actual.TypeCount}.");
        }

        if (expected.DirectiveCount != actual.DirectiveCount)
        {
            throw new JsonException(
                $"GraphQL {label} inventory mismatch: expected directiveCount {expected.DirectiveCount}, found {actual.DirectiveCount}.");
        }

        if (!string.Equals(expected.QueryType, actual.QueryType, StringComparison.Ordinal) ||
            !string.Equals(expected.MutationType, actual.MutationType, StringComparison.Ordinal) ||
            !string.Equals(expected.SubscriptionType, actual.SubscriptionType, StringComparison.Ordinal))
        {
            throw new JsonException(
                $"GraphQL {label} inventory mismatch: expected root types ({expected.QueryType}, {expected.MutationType}, {expected.SubscriptionType}) but found ({actual.QueryType}, {actual.MutationType}, {actual.SubscriptionType}).");
        }
    }

    private static void VerifyOpenApiMetadata(OpenApiCatalog catalog, RestProvenance expected, string openApiPath)
    {
        if (!string.Equals(catalog.SpecVersion, expected.SpecVersion, StringComparison.Ordinal))
        {
            throw new JsonException(
                $"OpenAPI specification '{openApiPath}' has info.version '{catalog.SpecVersion}', expected '{expected.SpecVersion}'.");
        }

        if (catalog.OperationCount != expected.OperationCount)
        {
            throw new JsonException(
                $"OpenAPI specification '{openApiPath}' has {catalog.OperationCount} operations, expected {expected.OperationCount}.");
        }

        int uniqueOperationIds = catalog.Operations.Select(static operation => operation.OperationId)
            .Distinct(StringComparer.Ordinal)
            .Count();
        if (uniqueOperationIds != expected.UniqueOperationIdCount)
        {
            throw new JsonException(
                $"OpenAPI specification '{openApiPath}' has {uniqueOperationIds} unique operationIds, expected {expected.UniqueOperationIdCount}.");
        }

        int uniqueRoutes = catalog.Operations.Select(static operation => operation.Method + " " + operation.Path)
            .Distinct(StringComparer.Ordinal)
            .Count();
        if (uniqueRoutes != expected.UniqueRouteCount)
        {
            throw new JsonException(
                $"OpenAPI specification '{openApiPath}' has {uniqueRoutes} unique routes, expected {expected.UniqueRouteCount}.");
        }
    }

    private static void VerifyFile(string path, string expectedHash, long expectedSize, string label)
    {
        if (!File.Exists(path))
        {
            throw new ArgumentException($"{label} file '{path}' does not exist.");
        }

        byte[] content = File.ReadAllBytes(path);
        VerifyBytes(content, expectedHash, expectedSize, label);
    }

    private static void VerifyBytes(byte[] payload, string expectedHash, long expectedSize, string label)
    {
        if (payload.LongLength != expectedSize)
        {
            throw new JsonException($"{label} size mismatch: expected {expectedSize}, found {payload.LongLength}.");
        }

        string hash = Convert.ToHexStringLower(SHA256.HashData(payload));
        if (!string.Equals(hash, expectedHash, StringComparison.Ordinal))
        {
            throw new JsonException($"{label} SHA-256 mismatch: expected {expectedHash}, found {hash}.");
        }
    }

    private static string ComputeFileHash(string path)
    {
        return Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    }

    private static int VerifyManifest(string outputPath, byte[] expected, Manifest manifest)
    {
        if (!File.Exists(outputPath))
        {
            Console.Error.WriteLine($"OpenAPI manifest '{outputPath}' is missing. Run with --write.");
            return 1;
        }

        if (!File.ReadAllBytes(outputPath).AsSpan().SequenceEqual(expected))
        {
            Console.Error.WriteLine(
                $"OpenAPI manifest '{outputPath}' is stale for GitLab {manifest.SpecVersion}. Run with --write and review the operation and coverage-ledger diff.");
            return 1;
        }

        Console.WriteLine(
            $"Verified {manifest.OperationCount} operations from GitLab {manifest.SpecVersion} ({manifest.CoverageSummary.MappedOperationCount} source-verified mappings).");
        return 0;
    }

    private static byte[] Serialize(Manifest manifest)
    {
        using MemoryStream stream = new();
        using (Utf8JsonWriter writer = new(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            writer.WriteNumber("schemaVersion", manifest.SchemaVersion);
            writer.WriteString("specVersion", manifest.SpecVersion);
            writer.WriteNumber("operationCount", manifest.OperationCount);
            writer.WriteString("indexSha256", manifest.IndexSha256);
            WriteCoverageSummary(writer, manifest.CoverageSummary);
            writer.WriteStartArray("operations");
            foreach (Operation operation in manifest.Operations)
            {
                writer.WriteStartObject();
                writer.WriteString("operationId", operation.OperationId);
                writer.WriteString("tag", operation.Tag);
                writer.WriteString("method", operation.Method);
                writer.WriteString("path", operation.Path);
                writer.WriteBoolean("deprecated", operation.Deprecated);
                writer.WriteBoolean("proseDeprecated", operation.ProseDeprecated);
                writer.WriteBoolean("hasRequestBody", operation.HasRequestBody);
                writer.WriteBoolean("hasResponseBody", operation.HasResponseBody);
                WriteSchemaReferences(writer, "requestSchemaRefs", operation.RequestSchemaRefs);
                WriteSchemaReferences(writer, "responseSchemaRefs", operation.ResponseSchemaRefs);
                WriteCoverage(writer,
                    operation.Coverage ?? throw new InvalidOperationException("Coverage was not resolved."));
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return stream.ToArray();
    }

    private static void WriteCoverageSummary(Utf8JsonWriter writer, CoverageSummary summary)
    {
        writer.WritePropertyName("coverageSummary");
        writer.WriteStartObject();
        writer.WriteNumber("ledgerSchemaVersion", summary.LedgerSchemaVersion);
        writer.WriteNumber("mappedOperationCount", summary.MappedOperationCount);
        writer.WriteNumber("excludedOperationCount", summary.ExcludedOperationCount);
        writer.WriteNumber("unmappedOperationCount", summary.UnmappedOperationCount);
        writer.WriteString("unmappedReason", summary.UnmappedReason);
        writer.WriteEndObject();
    }

    private static void WriteCoverage(Utf8JsonWriter writer, Coverage coverage)
    {
        writer.WritePropertyName("coverage");
        writer.WriteStartObject();
        writer.WriteString("state", coverage.State);
        writer.WriteString("reason", coverage.Reason);
        if (coverage.ClientInterface is not null)
        {
            writer.WriteString("clientInterface", coverage.ClientInterface);
            writer.WriteString("endpointType", coverage.EndpointType);
            writer.WriteStartArray("clientMethods");
            foreach (CoverageMethod method in coverage.Methods)
            {
                writer.WriteStringValue(method.ClientMethod);
            }

            writer.WriteEndArray();
            writer.WriteStartArray("endpointMethods");
            foreach (CoverageMethod method in coverage.Methods)
            {
                writer.WriteStringValue(method.EndpointMethod);
            }

            writer.WriteEndArray();
        }

        writer.WriteEndObject();
    }

    private static void WriteSchemaReferences(Utf8JsonWriter writer, string propertyName,
        IReadOnlyList<string> references)
    {
        writer.WritePropertyName(propertyName);
        writer.WriteStartArray();
        foreach (string reference in references)
        {
            writer.WriteStringValue(reference);
        }

        writer.WriteEndArray();
    }

    private static void Write(string outputPath, byte[] content)
    {
        string? directory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string temporaryPath = outputPath + ".tmp";
        File.WriteAllBytes(temporaryPath, content);
        File.Move(temporaryPath, outputPath, true);
    }

    private static bool IsExpectedTransportCall(string httpMethod, string transportCall)
    {
        return httpMethod switch
        {
            "GET" => string.Equals(transportCall, "GetAsync", StringComparison.Ordinal),
            "PUT" => string.Equals(transportCall, "PutAsync", StringComparison.Ordinal) ||
                     string.Equals(transportCall, "PutFileAsync", StringComparison.Ordinal) ||
                     string.Equals(transportCall, "PutMultipartFormAsync", StringComparison.Ordinal) ||
                     string.Equals(transportCall, "PutUrlEncodedFormAsync", StringComparison.Ordinal),
            "POST" => string.Equals(transportCall, "PostAsync", StringComparison.Ordinal) ||
                      string.Equals(transportCall, "PostFileAsync", StringComparison.Ordinal) ||
                      string.Equals(transportCall, "PostMultipartFormAsync", StringComparison.Ordinal) ||
                      string.Equals(transportCall, "PostUrlEncodedFormAsync", StringComparison.Ordinal),
            "DELETE" => string.Equals(transportCall, "DeleteAsync", StringComparison.Ordinal),
            "HEAD" => string.Equals(transportCall, "HeadAsync", StringComparison.Ordinal),
            "PATCH" => string.Equals(transportCall, "PatchAsync", StringComparison.Ordinal),
            _ => false
        };
    }

    private static string BuildRouteExpression(IReadOnlyList<string> routeSegments)
    {
        StringBuilder builder = new("GitLabRouteBuilder.Create(\"");
        builder.Append(routeSegments[0]);
        builder.Append("\")");
        for (int index = 1; index < routeSegments.Count; index++)
        {
            builder.Append(".Literal(\"");
            builder.Append(routeSegments[index]);
            builder.Append("\")");
        }

        return builder.ToString();
    }

    private static bool ContainsExpectedLiteralRoute(string normalizedMethodBody, string expectedRouteExpression)
    {
        int routeStart = normalizedMethodBody.IndexOf(expectedRouteExpression, StringComparison.Ordinal);
        if (routeStart < 0)
        {
            return false;
        }

        int buildStart = normalizedMethodBody.IndexOf(".Build()", routeStart + expectedRouteExpression.Length,
            StringComparison.Ordinal);
        if (buildStart < 0)
        {
            return false;
        }

        ReadOnlySpan<char> continuation = normalizedMethodBody.AsSpan(
            routeStart + expectedRouteExpression.Length,
            buildStart - routeStart - expectedRouteExpression.Length);
        return !continuation.Contains(".Literal(", StringComparison.Ordinal) &&
               !continuation.Contains(".Escaped(", StringComparison.Ordinal) &&
               !continuation.Contains(".Segment(", StringComparison.Ordinal) &&
               !continuation.Contains("GitLabRouteBuilder.Create(", StringComparison.Ordinal);
    }

    private static string ReadSourceFile(string path, string entryPath)
    {
        if (!File.Exists(path))
        {
            throw new JsonException($"{entryPath} expects source file '{path}', but it does not exist.");
        }

        return File.ReadAllText(path);
    }

    private static void RequireTypeDeclaration(string source, string typeKeyword, string typeName, string sourcePath,
        string entryPath)
    {
        if (!source.Contains(typeKeyword + " " + typeName, StringComparison.Ordinal))
        {
            throw new JsonException($"{entryPath} expects '{typeKeyword} {typeName}' in '{sourcePath}'.");
        }
    }

    private static bool ContainsMethodDeclaration(string source, string methodName)
    {
        int index = source.IndexOf(methodName, StringComparison.Ordinal);
        while (index >= 0)
        {
            int afterName = index + methodName.Length;
            int openingParenthesis = SkipWhitespace(source, afterName);
            if (IsIdentifierBoundary(source, index - 1) && IsIdentifierBoundary(source, afterName) &&
                openingParenthesis < source.Length && source[openingParenthesis] == '(')
            {
                return true;
            }

            index = source.IndexOf(methodName, afterName, StringComparison.Ordinal);
        }

        return false;
    }

    private static string ExtractMethodBody(string source, string methodName, string sourcePath, string entryPath)
    {
        int index = source.IndexOf(methodName, StringComparison.Ordinal);
        while (index >= 0)
        {
            int afterName = index + methodName.Length;
            int openingParenthesis = SkipWhitespace(source, afterName);
            if (!IsIdentifierBoundary(source, index - 1) || !IsIdentifierBoundary(source, afterName) ||
                openingParenthesis >= source.Length || source[openingParenthesis] != '(')
            {
                index = source.IndexOf(methodName, afterName, StringComparison.Ordinal);
                continue;
            }

            int closingParenthesis = FindMatchingDelimiter(source, openingParenthesis, '(', ')');
            if (closingParenthesis < 0)
            {
                throw new JsonException(
                    $"{entryPath} cannot parse endpoint method '{methodName}' in '{sourcePath}': unbalanced parameter list.");
            }

            int openingBrace = FindNextCodeCharacter(source, closingParenthesis + 1, '{');
            if (openingBrace >= 0)
            {
                int closingBrace = FindMatchingDelimiter(source, openingBrace, '{', '}');
                if (closingBrace < 0)
                {
                    throw new JsonException(
                        $"{entryPath} cannot parse endpoint method '{methodName}' in '{sourcePath}': unbalanced method body.");
                }

                return source.Substring(openingBrace, closingBrace - openingBrace + 1);
            }

            index = source.IndexOf(methodName, afterName, StringComparison.Ordinal);
        }

        throw new JsonException($"{entryPath} endpoint method '{methodName}' is not implemented in '{sourcePath}'.");
    }

    private static int FindMatchingDelimiter(string source, int openingIndex, char opening, char closing)
    {
        int depth = 0;
        for (int index = openingIndex; index < source.Length; index++)
        {
            char current = source[index];
            if (current == '/' && index + 1 < source.Length)
            {
                if (source[index + 1] == '/')
                {
                    index = FindLineEnd(source, index + 2);
                    continue;
                }

                if (source[index + 1] == '*')
                {
                    index = FindBlockCommentEnd(source, index + 2);
                    continue;
                }
            }

            if (current == '"' || current == '\'')
            {
                index = FindStringEnd(source, index, current);
                continue;
            }

            if (current == opening)
            {
                depth++;
            }
            else if (current == closing && --depth == 0)
            {
                return index;
            }
        }

        return -1;
    }

    private static int FindNextCodeCharacter(string source, int startIndex, char expected)
    {
        for (int index = startIndex; index < source.Length; index++)
        {
            char current = source[index];
            if (current == '/' && index + 1 < source.Length)
            {
                if (source[index + 1] == '/')
                {
                    index = FindLineEnd(source, index + 2);
                    continue;
                }

                if (source[index + 1] == '*')
                {
                    index = FindBlockCommentEnd(source, index + 2);
                    continue;
                }
            }

            if (current == '"' || current == '\'')
            {
                index = FindStringEnd(source, index, current);
                continue;
            }

            if (current == expected)
            {
                return index;
            }
        }

        return -1;
    }

    private static int FindLineEnd(string source, int startIndex)
    {
        int index = source.IndexOf('\n', startIndex);
        return index < 0 ? source.Length : index;
    }

    private static int FindBlockCommentEnd(string source, int startIndex)
    {
        int index = source.IndexOf("*/", startIndex, StringComparison.Ordinal);
        return index < 0 ? source.Length : index + 1;
    }

    private static int FindStringEnd(string source, int openingIndex, char quote)
    {
        for (int index = openingIndex + 1; index < source.Length; index++)
        {
            if (source[index] == '\\')
            {
                index++;
                continue;
            }

            if (source[index] == quote)
            {
                return index;
            }
        }

        return source.Length;
    }

    private static string RemoveWhitespace(string value)
    {
        StringBuilder builder = new(value.Length);
        foreach (char character in value)
        {
            if (!char.IsWhiteSpace(character))
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }

    private static int SkipWhitespace(string source, int startIndex)
    {
        int index = startIndex;
        while (index < source.Length && char.IsWhiteSpace(source[index]))
        {
            index++;
        }

        return index;
    }

    private static bool IsIdentifierBoundary(string source, int index)
    {
        return index < 0 || index >= source.Length || (!char.IsLetterOrDigit(source[index]) && source[index] != '_');
    }

    private static bool IsHttpMethod(string value)
    {
        return value is "get" or "post" or "put" or "delete" or "head" or "patch" or "options";
    }

    private static string ExtractTag(YamlMappingNode methodMapping)
    {
        if (!methodMapping.Children.TryGetValue(new YamlScalarNode("tags"), out YamlNode? node) ||
            node is not YamlSequenceNode tags ||
            tags.Children.Count == 0)
        {
            return "Uncategorized";
        }

        return (tags.Children[0] as YamlScalarNode)?.Value is { Length: > 0 } value ? value : "Uncategorized";
    }

    private static bool ContainsDeprecatedLanguage(YamlMappingNode methodMapping)
    {
        return ContainsWord(methodMapping, "summary", "deprecated") ||
               ContainsWord(methodMapping, "description", "deprecated");
    }

    private static bool ContainsWord(YamlMappingNode mapping, string key, string value)
    {
        if (!mapping.Children.TryGetValue(new YamlScalarNode(key), out YamlNode? node) ||
            node is not YamlScalarNode scalar ||
            scalar.Value is null)
        {
            return false;
        }

        return scalar.Value.Contains(value, StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryFindRequestSchema(YamlMappingNode methodMapping, out YamlNode? requestSchema)
    {
        requestSchema = null;
        if (!methodMapping.Children.TryGetValue(new YamlScalarNode("requestBody"), out YamlNode? requestBodyNode) ||
            requestBodyNode is not YamlMappingNode requestBody)
        {
            return false;
        }

        if (!requestBody.Children.TryGetValue(new YamlScalarNode("content"), out YamlNode? contentNode) ||
            contentNode is not YamlMappingNode content)
        {
            return false;
        }

        foreach ((_, YamlMappingNode mediaType) in EnumerateSortedMappings(content))
        {
            if (mediaType.Children.TryGetValue(new YamlScalarNode("schema"), out YamlNode? schema))
            {
                requestSchema = schema;
                return true;
            }
        }

        return false;
    }

    private static bool TryFindResponseSchema(YamlMappingNode methodMapping, out YamlNode? responseSchema)
    {
        responseSchema = null;
        if (!methodMapping.Children.TryGetValue(new YamlScalarNode("responses"), out YamlNode? responsesNode) ||
            responsesNode is not YamlMappingNode responses)
        {
            return false;
        }

        List<YamlNode> candidateOrder = [];
        foreach ((string statusCode, YamlNode responseNode) in EnumerateSortedMappingsRaw(responses))
        {
            if (statusCode.StartsWith('2'))
            {
                candidateOrder.Add(responseNode);
            }
        }

        foreach ((string _, YamlNode responseNode) in EnumerateSortedMappingsRaw(responses))
        {
            candidateOrder.Add(responseNode);
        }

        foreach (YamlNode candidate in candidateOrder)
        {
            if (candidate is not YamlMappingNode response ||
                !response.Children.TryGetValue(new YamlScalarNode("content"), out YamlNode? contentNode) ||
                contentNode is not YamlMappingNode content)
            {
                continue;
            }

            foreach ((_, YamlMappingNode mediaType) in EnumerateSortedMappings(content))
            {
                if (mediaType.Children.TryGetValue(new YamlScalarNode("schema"), out YamlNode? schema))
                {
                    responseSchema = schema;
                    return true;
                }
            }
        }

        return false;
    }

    private static List<string> GetSchemaReferences(YamlNode schema)
    {
        HashSet<string> references = [with(StringComparer.Ordinal)];
        CollectSchemaReferences(schema, references);
        return [.. references.OrderBy(static reference => reference, StringComparer.Ordinal)];
    }

    private static void CollectSchemaReferences(YamlNode node, HashSet<string> references)
    {
        switch (node)
        {
            case YamlMappingNode mapping:
                foreach ((string key, YamlNode childNode) in EnumerateMappings(mapping))
                {
                    if (string.Equals(key, "$ref", StringComparison.Ordinal) &&
                        childNode is YamlScalarNode refNode &&
                        !string.IsNullOrWhiteSpace(refNode.Value))
                    {
                        references.Add(NormalizeSchemaReference(refNode.Value));
                    }

                    CollectSchemaReferences(childNode, references);
                }

                break;
            case YamlSequenceNode sequence:
                foreach (YamlNode childNode in sequence.Children)
                {
                    CollectSchemaReferences(childNode, references);
                }

                break;
        }
    }

    private static string NormalizeSchemaReference(string reference)
    {
        int index = reference.LastIndexOf('/');
        return index >= 0 && index < reference.Length - 1 ? reference[(index + 1)..] : reference;
    }

    private static IEnumerable<(string Key, YamlNode Node)> EnumerateMappings(YamlMappingNode mapping)
    {
        foreach (KeyValuePair<YamlNode, YamlNode> entry in mapping.Children)
        {
            if (entry.Key is not YamlScalarNode keyNode || string.IsNullOrWhiteSpace(keyNode.Value))
            {
                continue;
            }

            yield return (keyNode.Value!, entry.Value);
        }
    }

    private static IEnumerable<(string Key, YamlMappingNode Node)> EnumerateSortedMappings(YamlMappingNode mapping)
    {
        return EnumerateMappings(mapping)
            .Where(static entry => entry.Node is YamlMappingNode)
            .Select(static entry => (entry.Key, (YamlMappingNode)entry.Node))
            .OrderBy(static entry => entry.Key, StringComparer.Ordinal);
    }

    private static IEnumerable<(string Key, YamlNode Node)> EnumerateSortedMappingsRaw(YamlMappingNode mapping)
    {
        return EnumerateMappings(mapping).OrderBy(static entry => entry.Key, StringComparer.Ordinal);
    }

    private static YamlMappingNode RequiredMapping(YamlMappingNode parent, string key, string sourcePath)
    {
        if (!parent.Children.TryGetValue(new YamlScalarNode(key), out YamlNode? value) ||
            value is not YamlMappingNode mapping)
        {
            throw new JsonException($"OpenAPI document '{sourcePath}' does not have object '{key}'.");
        }

        return mapping;
    }

    private static string RequiredScalar(YamlMappingNode parent, string key, string sourcePath)
    {
        if (!parent.Children.TryGetValue(new YamlScalarNode(key), out YamlNode? value) ||
            value is not YamlScalarNode scalar ||
            string.IsNullOrWhiteSpace(scalar.Value))
        {
            throw new JsonException($"OpenAPI document '{sourcePath}' does not have non-empty scalar '{key}'.");
        }

        return scalar.Value!;
    }

    private static HashSet<string> CollectNames(JsonElement parent, string property)
    {
        HashSet<string> values = [with(StringComparer.Ordinal)];
        if (!parent.TryGetProperty(property, out JsonElement list) || list.ValueKind != JsonValueKind.Array)
        {
            return values;
        }

        foreach (JsonElement item in list.EnumerateArray())
        {
            if (!item.TryGetProperty("name", out JsonElement nameElement) ||
                nameElement.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            string? value = nameElement.GetString();
            if (!string.IsNullOrWhiteSpace(value))
            {
                values.Add(value);
            }
        }

        return values;
    }

    private static string RequiredTypeName(JsonElement schema, string propertyName, string sourcePath)
    {
        if (!schema.TryGetProperty(propertyName, out JsonElement node) || node.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException($"{sourcePath} does not have object '{propertyName}'.");
        }

        return RequiredString(node, "name", sourcePath + " " + propertyName);
    }

    private static void EnsureSubset(HashSet<string> candidateSubset, HashSet<string> superset, string label)
    {
        foreach (string value in candidateSubset)
        {
            if (!superset.Contains(value))
            {
                throw new JsonException($"{label} contains '{value}' which is absent from the full schema.");
            }
        }
    }

    private static void EnsureObject(JsonElement element, string sourcePath)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException($"'{sourcePath}' must be a JSON object.");
        }
    }

    private static void EnsureOnlyProperties(JsonElement element, string sourcePath, params string[] allowedProperties)
    {
        EnsureObject(element, sourcePath);
        foreach (JsonProperty property in element.EnumerateObject())
        {
            if (!allowedProperties.Contains(property.Name, StringComparer.Ordinal))
            {
                throw new JsonException($"'{sourcePath}' contains unsupported property '{property.Name}'.");
            }
        }
    }

    private static JsonElement RequiredObject(JsonElement element, string propertyName, string sourcePath)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement property) ||
            property.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException($"'{sourcePath}' does not have object '{propertyName}'.");
        }

        return property;
    }

    private static string RequiredIdentifier(JsonElement element, string propertyName, string sourcePath)
    {
        string value = RequiredString(element, propertyName, sourcePath);
        if (!IsIdentifier(value))
        {
            throw new JsonException($"'{sourcePath}' property '{propertyName}' must be a C# identifier.");
        }

        return value;
    }

    private static bool IsIdentifier(string value)
    {
        if (value.Length == 0 || !IsIdentifierStart(value[0]))
        {
            return false;
        }

        for (int index = 1; index < value.Length; index++)
        {
            if (!char.IsLetterOrDigit(value[index]) && value[index] != '_')
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsIdentifierStart(char value)
    {
        return char.IsLetter(value) || value == '_';
    }

    private static string RequiredString(JsonElement element, string propertyName, string sourcePath)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement property) ||
            property.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(property.GetString()))
        {
            throw new JsonException($"'{sourcePath}' does not have a non-empty string '{propertyName}'.");
        }

        return property.GetString()!;
    }

    private static int RequiredInt32(JsonElement element, string propertyName, string sourcePath)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement property) ||
            property.ValueKind != JsonValueKind.Number ||
            !property.TryGetInt32(out int value))
        {
            throw new JsonException($"'{sourcePath}' does not have an Int32 '{propertyName}'.");
        }

        return value;
    }

    private static long RequiredInt64(JsonElement element, string propertyName, string sourcePath)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement property) ||
            property.ValueKind != JsonValueKind.Number ||
            !property.TryGetInt64(out long value))
        {
            throw new JsonException($"'{sourcePath}' does not have an Int64 '{propertyName}'.");
        }

        return value;
    }

    private static bool RequiredBoolean(JsonElement element, string propertyName, string sourcePath)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement property) ||
            (property.ValueKind != JsonValueKind.True && property.ValueKind != JsonValueKind.False))
        {
            throw new JsonException($"'{sourcePath}' does not have a Boolean '{propertyName}'.");
        }

        return property.GetBoolean();
    }

    private static bool OptionalBoolean(YamlMappingNode mapping, string propertyName)
    {
        if (!mapping.Children.TryGetValue(new YamlScalarNode(propertyName), out YamlNode? node) ||
            node is not YamlScalarNode scalar ||
            scalar.Value is null)
        {
            return false;
        }

        return bool.TryParse(scalar.Value, out bool value) && value;
    }

    private static JsonElement RequiredArray(JsonElement element, string propertyName, string sourcePath)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement property) ||
            property.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException($"'{sourcePath}' does not have an array '{propertyName}'.");
        }

        return property;
    }

    private sealed record Manifest(
        int SchemaVersion,
        string SpecVersion,
        int OperationCount,
        string IndexSha256,
        CoverageSummary CoverageSummary,
        List<Operation> Operations);

    private sealed record CoverageSummary(
        int LedgerSchemaVersion,
        int MappedOperationCount,
        int ExcludedOperationCount,
        int UnmappedOperationCount,
        string UnmappedReason);

    private sealed record CoverageLedger(IReadOnlyList<CoverageEntry> Entries);

    private sealed record CoverageEntry(
        string OperationId,
        CoverageState State,
        string Reason,
        string? ClientInterface,
        string? EndpointType,
        string? TransportCall,
        IReadOnlyList<string> RouteSegments,
        IReadOnlyList<CoverageMethod> Methods)
    {
        public Coverage ToManifestCoverage()
        {
            return new Coverage(State == CoverageState.Mapped ? "mapped" : "excluded", Reason, ClientInterface,
                EndpointType, Methods);
        }
    }

    private sealed record Coverage(
        string State,
        string Reason,
        string? ClientInterface,
        string? EndpointType,
        IReadOnlyList<CoverageMethod> Methods)
    {
        public static Coverage Unmapped(string reason)
        {
            return new Coverage("unmapped", reason, null, null, []);
        }
    }

    private sealed record CoverageMethod(string ClientMethod, string EndpointMethod);

    private enum CoverageState
    {
        Mapped,
        Excluded
    }

    private sealed record OpenApiCatalog(string SpecVersion, List<Operation> Operations)
    {
        public int OperationCount => Operations.Count;
    }

    private readonly record struct Operation(
        string OperationId,
        string Tag,
        string Method,
        string Path,
        bool Deprecated,
        bool ProseDeprecated,
        bool HasRequestBody,
        bool HasResponseBody,
        IReadOnlyList<string> RequestSchemaRefs,
        IReadOnlyList<string> ResponseSchemaRefs,
        Coverage? Coverage);

    private sealed record ContractProvenance(
        string GitLabTag,
        string GitLabCommit,
        RestProvenance Rest,
        GraphQlProvenance GraphQl);

    private sealed record RestProvenance(
        string SpecVersion,
        string SourceUrl,
        string RelativePath,
        string Sha256,
        long SizeBytes,
        int OperationCount,
        int UniqueOperationIdCount,
        int UniqueRouteCount);

    private sealed record GraphQlProvenance(GraphQlSourceProvenance Full, GraphQlSourceProvenance NoDeprecated);

    private sealed record GraphQlSourceProvenance(string SourceUrl, string Sha256, long SizeBytes);

    private sealed record GraphQlSemanticInventory(
        int SchemaVersion,
        string GitLabTag,
        string GitLabCommit,
        GraphQlInventoryEntry Full,
        GraphQlInventoryEntry NoDeprecated,
        int NoDeprecatedTypesMissingFromFull);

    private sealed record GraphQlInventoryEntry(
        int TypeCount,
        int DirectiveCount,
        string QueryType,
        string MutationType,
        string SubscriptionType);

    private sealed record GraphQlSchemaSummary(
        int TypeCount,
        int DirectiveCount,
        string QueryType,
        string MutationType,
        string SubscriptionType,
        HashSet<string> TypeNames,
        Dictionary<string, GraphQlTypeShape> TypeShapes);

    private sealed record GraphQlTypeShape(
        string Name,
        string Kind,
        HashSet<string> Fields,
        HashSet<string> InputFields,
        HashSet<string> EnumValues);

    private sealed record Command(
        CommandKind Kind,
        string OpenApiPath,
        string OutputPath,
        string LedgerPath,
        string ClientSourceRoot,
        string ProvenancePath,
        string GraphQlInventoryPath,
        string? LocalGraphQlFullPath,
        string? LocalGraphQlNoDeprecatedPath)
    {
        public static Command Parse(string[] arguments)
        {
            CommandKind? kind = null;
            string openApiPath = Path.Combine("contracts", "gitlab", "19.6.4", "openapi", "openapi_v3.yaml");
            string outputPath = Path.Combine("tools", "GitLab.Client.OpenApiGen", "OpenApiManifest.json");
            string ledgerPath = Path.Combine("tools", "GitLab.Client.OpenApiGen", "OperationCoverageLedger.json");
            string clientSourceRoot = Path.Combine("src", "GitLab.Client");
            string provenancePath = Path.Combine("contracts", "gitlab", "19.6.4", "ContractProvenance.json");
            string graphQlInventoryPath = Path.Combine("contracts", "gitlab", "19.6.4", "graphql",
                "GraphQlSemanticInventory.json");
            string? localGraphQlFullPath = null;
            string? localGraphQlNoDeprecatedPath = null;

            for (int index = 0; index < arguments.Length; index++)
            {
                switch (arguments[index])
                {
                    case "--write":
                        kind = SetKind(kind, CommandKind.ManifestWrite);
                        break;
                    case "--verify":
                        kind = SetKind(kind, CommandKind.ManifestVerify);
                        break;
                    case "--verify-contracts":
                        kind = SetKind(kind, CommandKind.VerifyContracts);
                        break;
                    case "--openapi" when index + 1 < arguments.Length:
                        openApiPath = arguments[++index];
                        break;
                    case "--output" when index + 1 < arguments.Length:
                        outputPath = arguments[++index];
                        break;
                    case "--ledger" when index + 1 < arguments.Length:
                        ledgerPath = arguments[++index];
                        break;
                    case "--client-source-root" when index + 1 < arguments.Length:
                        clientSourceRoot = arguments[++index];
                        break;
                    case "--provenance" when index + 1 < arguments.Length:
                        provenancePath = arguments[++index];
                        break;
                    case "--graphql-inventory" when index + 1 < arguments.Length:
                        graphQlInventoryPath = arguments[++index];
                        break;
                    case "--graphql-full-path" when index + 1 < arguments.Length:
                        localGraphQlFullPath = arguments[++index];
                        break;
                    case "--graphql-no-deprecated-path" when index + 1 < arguments.Length:
                        localGraphQlNoDeprecatedPath = arguments[++index];
                        break;
                    default:
                        throw new ArgumentException(
                            "Usage: GitLab.Client.OpenApiGen (--write|--verify|--verify-contracts) [--openapi <contracts/gitlab/19.6.4/openapi/openapi_v3.yaml>] [--output <manifest.json>] [--ledger <coverage.json>] [--client-source-root <src/GitLab.Client>] [--provenance <contracts/gitlab/19.6.4/ContractProvenance.json>] [--graphql-inventory <contracts/gitlab/19.6.4/graphql/GraphQlSemanticInventory.json>] [--graphql-full-path <introspection_result.json>] [--graphql-no-deprecated-path <introspection_result_no_deprecated.json>].");
                }
            }

            return new Command(
                kind ?? throw new ArgumentException("Specify --write, --verify, or --verify-contracts."),
                openApiPath,
                outputPath,
                ledgerPath,
                clientSourceRoot,
                provenancePath,
                graphQlInventoryPath,
                localGraphQlFullPath,
                localGraphQlNoDeprecatedPath);
        }

        private static CommandKind SetKind(CommandKind? existing, CommandKind requested)
        {
            if (existing is not null && existing != requested)
            {
                throw new ArgumentException("Specify exactly one command mode.");
            }

            return requested;
        }
    }

    private enum CommandKind
    {
        ManifestWrite,
        ManifestVerify,
        VerifyContracts
    }

    private enum CommandMode
    {
        Write,
        Verify
    }
}