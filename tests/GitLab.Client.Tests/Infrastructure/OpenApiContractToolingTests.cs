using System.Security.Cryptography;

using GitLab.Client.OpenApiGen;

namespace GitLab.Client.Tests.Infrastructure;

public sealed class OpenApiContractToolingTests
{
    [Fact]
    public void ManifestRoundTrip_UsesPinnedOpenApiInput()
    {
        using TempDirectory temp = TempDirectory.Create();
        string openApiPath = Path.Combine(temp.Path, "openapi.yaml");
        string ledgerPath = Path.Combine(temp.Path, "ledger.json");
        string outputPath = Path.Combine(temp.Path, "manifest.json");

        File.WriteAllText(openApiPath, """
                                       openapi: 3.0.0
                                       info:
                                         version: "19.6"
                                       paths:
                                         /api/v4/application/appearance:
                                           get:
                                             operationId: getApiV4ApplicationAppearance
                                             tags: [Instance]
                                             deprecated: false
                                             responses:
                                               "200":
                                                 description: ok
                                       """);
        File.WriteAllText(ledgerPath, """
                                      {
                                        "schemaVersion": 1,
                                        "specVersion": "19.6",
                                        "entries": []
                                      }
                                      """);

        int writeExitCode = Program.Main(
        [
            "--write",
            "--openapi", openApiPath,
            "--ledger", ledgerPath,
            "--output", outputPath,
            "--client-source-root", temp.Path
        ]);
        Assert.Equal(0, writeExitCode);

        int verifyExitCode = Program.Main(
        [
            "--verify",
            "--openapi", openApiPath,
            "--ledger", ledgerPath,
            "--output", outputPath,
            "--client-source-root", temp.Path
        ]);
        Assert.Equal(0, verifyExitCode);
    }

    [Fact]
    public void VerifyContracts_AcceptsLocalGraphQlOverrides()
    {
        using TempDirectory temp = TempDirectory.Create();
        string contractsRoot = Path.Combine(temp.Path, "contracts");
        string openApiDir = Path.Combine(contractsRoot, "openapi");
        string graphQlDir = Path.Combine(contractsRoot, "graphql");
        Directory.CreateDirectory(openApiDir);
        Directory.CreateDirectory(graphQlDir);

        string openApiPath = Path.Combine(openApiDir, "openapi_v3.yaml");
        File.WriteAllText(openApiPath, """
                                       openapi: 3.0.0
                                       info:
                                         version: "19.6"
                                       paths:
                                         /api/v4/application/appearance:
                                           get:
                                             operationId: getApiV4ApplicationAppearance
                                             tags: [Instance]
                                             deprecated: false
                                             responses:
                                               "200":
                                                 description: ok
                                       """);

        string fullGraphQlPath = Path.Combine(graphQlDir, "full.json");
        string noDeprecatedGraphQlPath = Path.Combine(graphQlDir, "noDeprecated.json");
        string graphQlPayload = """
                                {
                                  "data": {
                                    "__schema": {
                                      "queryType": { "name": "Query" },
                                      "mutationType": { "name": "Mutation" },
                                      "subscriptionType": { "name": "Subscription" },
                                      "directives": [],
                                      "types": [
                                        { "kind": "OBJECT", "name": "Query", "fields": [{ "name": "ping" }] },
                                        { "kind": "OBJECT", "name": "Mutation", "fields": [{ "name": "noop" }] },
                                        { "kind": "OBJECT", "name": "Subscription", "fields": [{ "name": "events" }] }
                                      ]
                                    }
                                  }
                                }
                                """;
        File.WriteAllText(fullGraphQlPath, graphQlPayload);
        File.WriteAllText(noDeprecatedGraphQlPath, graphQlPayload);

        string provenancePath = Path.Combine(contractsRoot, "ContractProvenance.json");
        string inventoryPath = Path.Combine(graphQlDir, "GraphQlSemanticInventory.json");

        byte[] openApiBytes = File.ReadAllBytes(openApiPath);
        byte[] fullBytes = File.ReadAllBytes(fullGraphQlPath);
        byte[] noDeprecatedBytes = File.ReadAllBytes(noDeprecatedGraphQlPath);

        string openApiHash = Convert.ToHexStringLower(SHA256.HashData(openApiBytes));
        string fullHash = Convert.ToHexStringLower(SHA256.HashData(fullBytes));
        string noDeprecatedHash = Convert.ToHexStringLower(SHA256.HashData(noDeprecatedBytes));

        File.WriteAllText(provenancePath, $$"""
                                            {
                                              "schemaVersion": 1,
                                              "gitLabTag": "v19.6.4-ee",
                                              "gitLabCommit": "73923d277b865e0eb2463c9e362ac9eb819bf2f2",
                                              "rest": {
                                                "specVersion": "19.6",
                                                "sourceUrl": "https://example.invalid/openapi.yaml",
                                                "relativePath": "openapi/openapi_v3.yaml",
                                                "sha256": "{{openApiHash}}",
                                                "sizeBytes": {{openApiBytes.Length}},
                                                "operationCount": 1,
                                                "uniqueOperationIdCount": 1,
                                                "uniqueRouteCount": 1
                                              },
                                              "graphql": {
                                                "full": {
                                                  "sourceUrl": "https://example.invalid/full.json",
                                                  "sha256": "{{fullHash}}",
                                                  "sizeBytes": {{fullBytes.Length}}
                                                },
                                                "noDeprecated": {
                                                  "sourceUrl": "https://example.invalid/no-deprecated.json",
                                                  "sha256": "{{noDeprecatedHash}}",
                                                  "sizeBytes": {{noDeprecatedBytes.Length}}
                                                }
                                              }
                                            }
                                            """);

        File.WriteAllText(inventoryPath, """
                                         {
                                           "schemaVersion": 1,
                                           "gitLabTag": "v19.6.4-ee",
                                           "gitLabCommit": "73923d277b865e0eb2463c9e362ac9eb819bf2f2",
                                           "full": {
                                             "typeCount": 3,
                                             "directiveCount": 0,
                                             "queryType": "Query",
                                             "mutationType": "Mutation",
                                             "subscriptionType": "Subscription"
                                           },
                                           "noDeprecated": {
                                             "typeCount": 3,
                                             "directiveCount": 0,
                                             "queryType": "Query",
                                             "mutationType": "Mutation",
                                             "subscriptionType": "Subscription"
                                           },
                                           "compatibility": {
                                             "noDeprecatedTypesMissingFromFull": 0
                                           }
                                         }
                                         """);

        int exitCode = Program.Main(
        [
            "--verify-contracts",
            "--provenance", provenancePath,
            "--graphql-inventory", inventoryPath,
            "--graphql-full-path", fullGraphQlPath,
            "--graphql-no-deprecated-path", noDeprecatedGraphQlPath
        ]);

        Assert.Equal(0, exitCode);
    }

    private sealed class TempDirectory : IDisposable
    {
        private TempDirectory(string path)
        {
            Path = path;
        }

        public string Path { get; }

        public void Dispose()
        {
            Directory.Delete(Path, true);
        }

        public static TempDirectory Create()
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "gitlab-client-tests",
                Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return new TempDirectory(path);
        }
    }
}