using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;
using Microsoft.OpenApi.YamlReader;
using Northgate.Api.Tests.Infrastructure;

namespace Northgate.Api.Tests.Contract;

/// <summary>
/// The running API matches especificacion/001-quote/contracts/openapi.yaml, the source of truth
/// for the frontend-backend contract (constitution Principles I and V; shift-left contract check).
/// </summary>
public partial class OpenApiContractTests(NorthgateApiFactory factory) : IClassFixture<NorthgateApiFactory>
{
    internal static string SpecificationRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "especificacion")))
        {
            dir = dir.Parent;
        }
        return Path.Combine(
            dir?.FullName ?? throw new DirectoryNotFoundException("Repository root not found."),
            "especificacion");
    }

    private static string ContractPath() =>
        Path.Combine(SpecificationRoot(), "001-quote", "contracts", "openapi.yaml");

    /// <summary>Every feature's contract: especificacion/*/contracts/openapi.yaml.</summary>
    internal static string[] FeatureContractPaths() =>
        Directory.GetDirectories(SpecificationRoot())
            .Select(feature => Path.Combine(feature, "contracts", "openapi.yaml"))
            .Where(File.Exists)
            .Order(StringComparer.Ordinal)
            .ToArray();

    internal static async Task<OpenApiDocument> Load(Stream stream, string format)
    {
        var settings = new OpenApiReaderSettings();
        settings.AddYamlReader();
        var result = await OpenApiDocument.LoadAsync(stream, format, settings, TestContext.Current.CancellationToken);
        return result.Document ?? throw new InvalidOperationException(
            "OpenAPI document could not be read: " + string.Join("; ", result.Diagnostic?.Errors.Select(e => e.Message) ?? []));
    }

    private static async Task<OpenApiDocument> Contract() => await LoadContract(ContractPath());

    internal static async Task<OpenApiDocument> LoadContract(string path)
    {
        await using var stream = File.OpenRead(path);
        return await Load(stream, "yaml");
    }

    private async Task<OpenApiDocument> Generated()
    {
        using var client = factory.CreateClient();
        await using var stream = await client.GetStreamAsync(new Uri("/openapi/v1.json", UriKind.Relative), TestContext.Current.CancellationToken);
        return await Load(stream, "json");
    }

    /// <summary>Every operation as "METHOD /full/path operationId status,status".</summary>
    private static string[] Operations(OpenApiDocument doc)
    {
        var prefix = doc.Servers?.FirstOrDefault()?.Url?.TrimEnd('/') ?? string.Empty;
        if (prefix.Contains("://", StringComparison.Ordinal)) { prefix = new Uri(prefix).AbsolutePath.TrimEnd('/'); }
        return doc.Paths
            .SelectMany(path => (path.Value.Operations ?? []).Select(op =>
                $"{op.Key.Method.ToUpperInvariant()} {prefix}{path.Key} {op.Value.OperationId} " +
                string.Join(",", (op.Value.Responses ?? []).Keys.Order(StringComparer.Ordinal))))
            .Order(StringComparer.Ordinal)
            .ToArray();
    }

    private static OpenApiOperation Operation(OpenApiDocument doc, string operationId) =>
        doc.Paths.Values
            .SelectMany(path => (path.Operations ?? []).Values)
            .Single(op => op.OperationId == operationId);

    private static IOpenApiSchema ResponseSchema(OpenApiDocument doc, string operationId, string status)
    {
        var response = Operation(doc, operationId).Responses![status];
        return response.Content!.Values.First().Schema!;
    }

    /// <summary>
    /// The contract's properties, plus <paramref name="added"/>: properties a later feature's
    /// contract adds to this schema (008 adds Quote.review and QuoteOptions.reviewThreshold).
    /// </summary>
    private static void AssertSameShape(string name, IOpenApiSchema contract, IOpenApiSchema generated, IEnumerable<string>? added = null)
    {
        var contractProperties = (contract.Properties ?? new Dictionary<string, IOpenApiSchema>()).Keys
            .Union(added ?? [], StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);
        var generatedProperties = (generated.Properties ?? new Dictionary<string, IOpenApiSchema>()).Keys.Order(StringComparer.Ordinal);
        Assert.True(
            contractProperties.SequenceEqual(generatedProperties),
            $"{name}: contract properties [{string.Join(", ", contractProperties)}] != generated [{string.Join(", ", generatedProperties)}]");

        var missingRequired = (contract.Required ?? new HashSet<string>()).Except(generated.Required ?? new HashSet<string>()).ToArray();
        Assert.True(missingRequired.Length == 0, $"{name}: the API does not guarantee required properties [{string.Join(", ", missingRequired)}]");
    }

    [Fact]
    [Trait("Spec", "FR-001")]
    [Trait("Spec", "FR-004")]
    [Trait("Spec", "US2-AS4")]
    public async Task FR001_paths_methods_operation_ids_and_status_codes_match_the_contract()
    {
        var contract = Operations(await Contract());

        Assert.Equal(
            ["GET /api/quote-options getQuoteOptions 200", "POST /api/quotes createQuote 201,400,500"],
            contract);

        // 001's operations stay exactly as contracted; later features add their own (003 P-11).
        var generated = Operations(await Generated());
        Assert.All(contract, operation => Assert.Contains(operation, generated));
    }

    [Fact]
    [Trait("Spec", "003:FR-016")]
    public async Task Every_published_operation_is_in_a_feature_contract()
    {
        var contracted = new HashSet<string>(StringComparer.Ordinal);
        foreach (var path in FeatureContractPaths())
        {
            contracted.UnionWith(Operations(await LoadContract(path)));
        }

        var undocumented = Operations(await Generated()).Where(operation => !contracted.Contains(operation)).ToArray();

        Assert.True(
            undocumented.Length == 0,
            $"Published but in no especificacion/*/contracts/openapi.yaml: {string.Join("; ", undocumented)}");
    }

    [Fact]
    [Trait("Spec", "FR-003")]
    [Trait("Spec", "FR-004")]
    [Trait("Spec", "FR-008")]
    [Trait("Spec", "US2-AS4")]
    public async Task FR003_FR004_response_schemas_match_the_contract()
    {
        var contract = await Contract();
        var generated = await Generated();

        var contractOptions = ResponseSchema(contract, "getQuoteOptions", "200");
        var generatedOptions = ResponseSchema(generated, "getQuoteOptions", "200");
        AssertSameShape("QuoteOptions", contractOptions, generatedOptions, await Added008("QuoteOptions"));
        AssertSameShape("RatingParameters", contractOptions.Properties!["rating"], generatedOptions.Properties!["rating"]);

        var contractQuote = ResponseSchema(contract, "createQuote", "201");
        var generatedQuote = ResponseSchema(generated, "createQuote", "201");
        AssertSameShape("Quote", contractQuote, generatedQuote, await Added008("Quote"));
        AssertSameShape("PremiumBreakdown", contractQuote.Properties!["breakdown"], generatedQuote.Properties!["breakdown"]);

        AssertSameShape("Problem (400)", ResponseSchema(contract, "createQuote", "400"), ResponseSchema(generated, "createQuote", "400"));
        AssertSameShape("Problem (500)", ResponseSchema(contract, "createQuote", "500"), ResponseSchema(generated, "createQuote", "500"));
    }
}
