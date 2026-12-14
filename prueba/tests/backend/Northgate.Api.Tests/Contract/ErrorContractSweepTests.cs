using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.OpenApi;
using Northgate.Api.Tests.Infrastructure;
using Northgate.Tests.Shared;

namespace Northgate.Api.Tests.Contract;

/// <summary>
/// NFR2 for every request (010): every operation that can refuse (all but those in
/// <see cref="CannotRefuse"/>) refuses in the one Problem format, with catalogued codes and
/// messages. Every contract, the feature contracts and the generated document, declares its
/// error responses as a Problem.
/// </summary>
public sealed partial class ErrorContractSweepTests(NorthgateApiFactory factory) : IClassFixture<NorthgateApiFactory>
{
    private const string ProblemContentType = "application/problem+json";

    /// <summary>
    /// One refusal or more per operation that can refuse (every operation not in
    /// <see cref="CannotRefuse"/>): operationId, method, path, JSON body (or none), expected
    /// status. None needs data set up first.
    /// </summary>
    public static TheoryData<string, string, string, string?, int> Refusals => new()
    {
        { "createQuote", "POST", "/api/quotes", "{}", 400 },
        { "getQuoteToIssue", "GET", "/api/quotes/Q-999999", null, 404 },
        { "reviewQuote", "POST", "/api/quotes/Q-999999/review", "{}", 400 },
        { "reviewQuote", "POST", "/api/quotes/Q-999999/review", """{"decision":"APPROVE","reviewerName":"Ana Garcia"}""", 404 },
        { "issuePolicy", "POST", "/api/policies", "{}", 400 },
        { "getPolicy", "GET", "/api/policies/P-999999", null, 404 },
        { "searchPolicies", "GET", "/api/policies?page=0", null, 400 },
        { "endorsePolicy", "POST", "/api/policies/P-999999/endorsements", "{}", 400 },
        { "cancelPolicy", "POST", "/api/policies/P-999999/cancellation", "{}", 400 },
    };

    private async Task<OpenApiDocument> Generated()
    {
        using var client = factory.CreateClient();
        await using var stream = await client.GetStreamAsync(new Uri("/openapi/v1.json", UriKind.Relative), TestContext.Current.CancellationToken);
        return await OpenApiContractTests.Load(stream, "json");
    }

    private static IEnumerable<(string OperationId, string Status, IOpenApiResponse Response)> Responses(OpenApiDocument doc) =>
        doc.Paths.Values
            .SelectMany(path => (path.Operations ?? []).Values)
            .SelectMany(op => (op.Responses ?? []).Select(response => (op.OperationId ?? "?", response.Key, response.Value)));

    private static bool IsError(string status) => status.StartsWith('4') || status.StartsWith('5');

    /// <summary>Why a response is not declared as a Problem, or null when it is.</summary>
    private static string? ProblemShapeIssue(IOpenApiResponse response)
    {
        var types = (response.Content ?? new Dictionary<string, OpenApiMediaType>()).Keys.ToArray();
        if (types is not [ProblemContentType])
        {
            return $"content types [{string.Join(", ", types)}], expected only {ProblemContentType}";
        }

        var schema = response.Content![ProblemContentType].Schema;
        var properties = schema?.Properties ?? new Dictionary<string, IOpenApiSchema>();
        string[] problem = ["type", "title", "status", "detail", "errors"];
        var missing = problem.Where(name => !properties.ContainsKey(name)).ToArray();
        if (missing.Length > 0)
        {
            return $"schema has no [{string.Join(", ", missing)}]";
        }

        var item = properties["errors"].Items?.Properties ?? new Dictionary<string, IOpenApiSchema>();
        string[] error = ["code", "field", "message"];
        var missingInError = error.Where(name => !item.ContainsKey(name)).ToArray();
        return missingInError.Length > 0 ? $"errors items have no [{string.Join(", ", missingInError)}]" : null;
    }

    [Fact]
    [Trait("Spec", "010:FR-003")]
    [Trait("Spec", "010:FR-001")]
    [Trait("Spec", "010:US1-AS2")]
    public async Task FR003_every_error_response_is_declared_as_a_Problem()
    {
        var documents = new List<(string Name, OpenApiDocument Doc)> { ("generated /openapi/v1.json", await Generated()) };
        foreach (var path in OpenApiContractTests.FeatureContractPaths())
        {
            documents.Add((Path.GetRelativePath(OpenApiContractTests.SpecificationRoot(), path), await OpenApiContractTests.LoadContract(path)));
        }

        var issues = documents
            .SelectMany(document => Responses(document.Doc)
                .Where(response => IsError(response.Status))
                .Select(response => (document.Name, response.OperationId, response.Status, Issue: ProblemShapeIssue(response.Response))))
            .Where(found => found.Issue is not null)
            .Select(found => $"{found.Name} {found.OperationId} {found.Status}: {found.Issue}")
            .ToArray();

        Assert.True(issues.Length == 0, "Error responses not declared as a Problem:\n" + string.Join("\n", issues));
    }

    [Theory]
    [MemberData(nameof(Refusals))]
    [Trait("Spec", "010:FR-001")]
    [Trait("Spec", "010:FR-002")]
    [Trait("Spec", "010:US1-AS1")]
    [Trait("Spec", "010:US1-AS2")]
    public async Task FR001_FR002_every_refusal_is_a_catalogued_Problem(string operationId, string method, string path, string? body, int status)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), new Uri(path, UriKind.Relative));
        if (body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal(ProblemContentType, response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(status, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("type").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("title").GetString()));

        var errors = problem.GetProperty("errors").EnumerateArray().ToArray();
        Assert.NotEmpty(errors);
        var catalogue = CatalogueMessages();
        foreach (var error in errors)
        {
            var code = error.GetProperty("code").GetString();
            var message = error.GetProperty("message").GetString();
            Assert.True(error.GetProperty("field").ValueKind is JsonValueKind.String or JsonValueKind.Null, $"{code}: field is not a string or null");
            Assert.NotNull(code);
            Assert.NotNull(message);

            Assert.True(catalogue.TryGetValue(code, out var messages), $"{operationId}: {code} is in no error-codes.md");
            var catalogued = Assert.Single(messages);
            Assert.True(MessageMatches(catalogued, message), $"{operationId} {code}: \"{message}\" is not the catalogue's \"{catalogued}\"");
        }

        var declared = Responses(await Generated())
            .Where(found => found.OperationId == operationId)
            .Select(found => found.Status);
        Assert.Contains(status.ToString(System.Globalization.CultureInfo.InvariantCulture), declared);
    }

    /// <summary>
    /// The refusal matches the Problem schema of every feature contract that declares its
    /// operation and status: each property's JSON type is one the schema allows (so a
    /// <c>"detail": null</c> needs <c>[string, "null"]</c>), required properties are present,
    /// and <c>errors</c> has at least its <c>minItems</c>, which must be 1 or more (FR-001: at
    /// least one error), and the schema lists type, title, status, detail and errors as
    /// required, since the API always sends them (FR-001). Names alone would not catch a
    /// contract that rejects the API's bodies
    /// (010 verification review).
    /// </summary>
    [Theory]
    [MemberData(nameof(Refusals))]
    [Trait("Spec", "010:FR-003")]
    [Trait("Spec", "010:FR-001")]
    [Trait("Spec", "010:US1-AS2")]
    public async Task FR003_every_refusal_matches_its_feature_contract(string operationId, string method, string path, string? body, int status)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), new Uri(path, UriKind.Relative));
        if (body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(status, (int)response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        var statusKey = status.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var declaring = new List<(string Name, IOpenApiSchema Schema)>();
        foreach (var contractPath in OpenApiContractTests.FeatureContractPaths())
        {
            var contract = await OpenApiContractTests.LoadContract(contractPath);
            declaring.AddRange(Responses(contract)
                .Where(found => found.OperationId == operationId && found.Status == statusKey)
                .Select(found => (Path.GetRelativePath(OpenApiContractTests.SpecificationRoot(), contractPath), found.Response.Content![ProblemContentType].Schema!)));
        }

        Assert.True(declaring.Count > 0, $"{operationId} {status}: no feature contract declares it");
        string[] alwaysSent = ["type", "title", "status", "detail", "errors"];
        var issues = declaring
            .SelectMany(found => alwaysSent
                .Where(name => !(found.Schema.Required?.Contains(name) ?? false))
                .Select(name => $"{name} is always sent but not required")
                .Concat(SchemaIssues(found.Schema, problem, ""))
                .Select(issue => $"{found.Name} {operationId} {status}: {issue}"))
            .ToArray();
        Assert.True(issues.Length == 0, "Refusal does not match its contract:\n" + string.Join("\n", issues));
    }

    /// <summary>Where <paramref name="value"/> breaks <paramref name="schema"/>: types, required, minItems, recursively.</summary>
    private static IEnumerable<string> SchemaIssues(IOpenApiSchema schema, JsonElement value, string at)
    {
        if (schema.Type is { } allowed && !Allows(allowed, value.ValueKind))
        {
            yield return $"{(at.Length == 0 ? "body" : at.TrimEnd('.'))} is {value.ValueKind}, schema allows {allowed}";
            yield break;
        }

        if (value.ValueKind == JsonValueKind.Object)
        {
            foreach (var name in schema.Required ?? new HashSet<string>())
            {
                if (!value.TryGetProperty(name, out _)) { yield return $"{at}{name} is required but missing"; }
            }
            foreach (var (name, property) in schema.Properties ?? new Dictionary<string, IOpenApiSchema>())
            {
                if (!value.TryGetProperty(name, out var child)) { continue; }
                foreach (var issue in SchemaIssues(property, child, $"{at}{name}.")) { yield return issue; }
            }
        }
        else if (value.ValueKind == JsonValueKind.Array)
        {
            if (at == "errors." && (schema.MinItems ?? 0) < 1)
            {
                yield return "errors declares no minItems of 1 or more";
            }
            if (value.GetArrayLength() < (schema.MinItems ?? 0))
            {
                yield return $"{at.TrimEnd('.')} has {value.GetArrayLength()} items, minItems is {schema.MinItems}";
            }
            if (schema.Items is { } items)
            {
                var index = 0;
                foreach (var element in value.EnumerateArray())
                {
                    foreach (var issue in SchemaIssues(items, element, $"{at}[{index++}].")) { yield return issue; }
                }
            }
        }
    }

    private static bool Allows(JsonSchemaType allowed, JsonValueKind kind) => kind switch
    {
        JsonValueKind.Null => allowed.HasFlag(JsonSchemaType.Null),
        JsonValueKind.String => allowed.HasFlag(JsonSchemaType.String),
        JsonValueKind.Number => allowed.HasFlag(JsonSchemaType.Number) || allowed.HasFlag(JsonSchemaType.Integer),
        JsonValueKind.True or JsonValueKind.False => allowed.HasFlag(JsonSchemaType.Boolean),
        JsonValueKind.Array => allowed.HasFlag(JsonSchemaType.Array),
        JsonValueKind.Object => allowed.HasFlag(JsonSchemaType.Object),
        _ => false,
    };

    /// <summary>
    /// The operations that take no input and so cannot be refused (010 spec, US1-AS1): only these
    /// may have no sweep row, and they must declare no 4xx.
    /// </summary>
    private static readonly string[] CannotRefuse = ["getQuoteOptions", "getPolicyOptions"];

    [Fact]
    [Trait("Spec", "010:FR-001")]
    [Trait("Spec", "010:FR-003")]
    public async Task SC001_the_sweep_covers_every_operation_that_can_refuse()
    {
        // Every operation, not only those declaring a 4xx: an endpoint that refuses but forgets
        // to declare it must still need a row (010 quality review F1).
        var responses = Responses(await Generated()).ToArray();
        var operations = responses.Select(found => found.OperationId).ToHashSet(StringComparer.Ordinal);
        var rows = Refusals.Select(row => (OperationId: row.Data.Item1, Status: row.Data.Item5)).ToArray();
        var swept = rows.Select(row => row.OperationId).ToHashSet(StringComparer.Ordinal);

        var missing = operations.Except(CannotRefuse).Except(swept).Order(StringComparer.Ordinal).ToArray();
        var extra = swept.Except(operations).Order(StringComparer.Ordinal).ToArray();
        Assert.True(
            missing.Length == 0 && extra.Length == 0,
            $"Operations with no sweep row: [{string.Join(", ", missing)}]; rows for unknown operations: [{string.Join(", ", extra)}]");

        var refusing = responses
            .Where(found => CannotRefuse.Contains(found.OperationId) && found.Status.StartsWith('4'))
            .Select(found => $"{found.OperationId} {found.Status}")
            .ToArray();
        Assert.True(refusing.Length == 0, $"Declared as unable to refuse, but declares a 4xx: [{string.Join(", ", refusing)}]");

        var undeclared = rows
            .Where(row => !responses.Any(found => found.OperationId == row.OperationId && found.Status == row.Status.ToString(System.Globalization.CultureInfo.InvariantCulture)))
            .Select(row => $"{row.OperationId} {row.Status}")
            .ToArray();
        Assert.True(undeclared.Length == 0, $"Rows whose status their operation does not declare: [{string.Join(", ", undeclared)}]");
    }

    /// <summary>
    /// Every server code in every especificacion/*/contracts/error-codes.md with its distinct
    /// messages. A code a later feature reuses appears in several catalogues with one message.
    /// </summary>
    private static Dictionary<string, string[]> CatalogueMessages() =>
        Directory.GetFiles(OpenApiContractTests.SpecificationRoot(), "error-codes.md", SearchOption.AllDirectories)
            .SelectMany(ErrorCatalogue.Read)
            .Where(row => row.IsServerCode())
            .GroupBy(row => row.Code, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Select(row => row.Message).Distinct(StringComparer.Ordinal).ToArray(), StringComparer.Ordinal);

    /// <summary>The catalogue message, with each {placeholder} standing for the value the server fills in.</summary>
    private static bool MessageMatches(string catalogued, string actual)
    {
        var pattern = "^" + string.Join(".+", Placeholder().Split(catalogued).Select(Regex.Escape)) + "$";
        return Regex.IsMatch(actual, pattern, RegexOptions.None, TimeSpan.FromSeconds(1));
    }

    [GeneratedRegex(@"\{\w+\}")]
    private static partial Regex Placeholder();
}
