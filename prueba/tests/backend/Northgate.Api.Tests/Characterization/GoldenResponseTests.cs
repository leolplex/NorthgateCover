using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Northgate.Api.Errors;
using Northgate.Api.Tests.Infrastructure;
using Northgate.BuildingBlocks.Tests.Rating;

namespace Northgate.Api.Tests.Characterization;

/// <summary>
/// Every observable R01 response, pinned verbatim (002 research M-08): status, content type,
/// Location and the exact body bytes as text. Each case runs on a fresh host, so references
/// start at Q-000001 and the clock is 2026-12-05T10:00 Europe/Madrid. Recorded on R01 in
/// tests/scenarios/r01-golden-responses.json; any difference fails. A later feature may re-record
/// it only to add its own operations to the OpenAPI case (003 did, for the policy endpoints).
/// </summary>
public sealed class GoldenResponseTests
{
    private const string FileName = "r01-golden-responses.json";

    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private sealed record Request(string Id, string Method, string Path, string? Body = null);

    public sealed record Response(
        string Id,
        string Method,
        string Path,
        string? RequestBody,
        int Status,
        string? ContentType,
        string? Location,
        string Body);

    private sealed record Golden(string Description, IReadOnlyList<string> Spec, IReadOnlyList<Response> Cases);

    private static string Quote(
        string name = "\"Corner Books\"", string type = "\"RETAIL_SHOP\"", string value = "200000.00", string start = "\"2026-12-05\"") =>
        $$"""{"businessName":{{name}},"businessType":{{type}},"insuredValue":{{value}},"startDate":{{start}}}""";

    private static IEnumerable<Request> Requests()
    {
        yield return new("quote-options", "GET", "/api/quote-options");

        foreach (var id in ReferenceCases.AllIds.Select(row => row.Data).Order(StringComparer.Ordinal))
        {
            var rc = ReferenceCases.Get(id);
            yield return new(id, "POST", "/api/quotes", Quote(
                type: $"\"{rc.BusinessType}\"",
                value: rc.InsuredValue.ToString("0.00", CultureInfo.InvariantCulture),
                start: "\"2027-01-15\""));
        }

        // The CreateQuoteValidationTests scenarios and 001's multi-error US2-AS3 request.
        yield return new("001:US2-AS1 value 9999.99", "POST", "/api/quotes", Quote(value: "9999.99"));
        yield return new("001:US2-AS2 start yesterday", "POST", "/api/quotes", Quote(start: "\"2026-12-04\""));
        yield return new("001:US2-AS3 empty name and 3000000", "POST", "/api/quotes", Quote(name: "\"\"", value: "3000000.00"));
        yield return new("001:US2-AS4 every field null", "POST", "/api/quotes", Quote(name: "null", type: "null", value: "null", start: "null"));
        yield return new("001:EC-002 above the maximum", "POST", "/api/quotes", Quote(value: "2000000.01"));
        yield return new("001:EC-003 more than 2 decimals", "POST", "/api/quotes", Quote(value: "150000.005"));
        yield return new("001:EC-003 zero", "POST", "/api/quotes", Quote(value: "0"));
        yield return new("001:EC-003 negative", "POST", "/api/quotes", Quote(value: "-5000"));
        yield return new("001:EC-010 whitespace name", "POST", "/api/quotes", Quote(name: "\"   \""));
        yield return new("001:EC-010 201 characters", "POST", "/api/quotes", Quote(name: $"\"{new string('a', 201)}\""));
        yield return new("001:EC-011 unknown type", "POST", "/api/quotes", Quote(type: "\"WAREHOUSE\""));
        yield return new("001:EC-007 today plus 61", "POST", "/api/quotes", Quote(start: "\"2027-02-04\""));
        yield return new("001:EC-015 text value", "POST", "/api/quotes", Quote(name: "\"\"", value: "\"abc\""));
        yield return new("001:EC-015 number as text", "POST", "/api/quotes", Quote(name: "\"\"", value: "\"200000.00\""));

        yield return new("malformed JSON body", "POST", "/api/quotes", "{\"businessName\":");
        yield return new("unknown route", "GET", "/api/nope");
        yield return new("method not allowed", "DELETE", "/api/quotes");
        yield return new("OpenAPI document", "GET", "/openapi/v1.json");
    }

    [Fact]
    [Trait("Spec", "002:FR-001")]
    [Trait("Spec", "002:FR-002")]
    [Trait("Spec", "002:FR-003")]
    [Trait("Spec", "002:US1-AS2")]
    [Trait("Spec", "002:US1-AS3")]
    [Trait("Spec", "002:US1-AS4")]
    [Trait("Spec", "002:SC-002")]
    public async Task Every_R01_response_is_unchanged()
    {
        var actual = new List<Response>();
        foreach (var request in Requests())
        {
            actual.Add(await SendToApi(request));
        }
        actual.Add(await UnexpectedFailure());

        if (GoldenFiles.IsWriting)
        {
            var golden = new Golden(
                "R01 responses recorded before the 002 restructure: status, content type, Location and the body verbatim. "
                + "Each case on a fresh host (references from Q-000001), today 2026-12-05 Europe/Madrid. Re-recorded only when a later feature adds to the API: the OpenAPI case gains its paths and schemas, and every other case stays as R01 wrote it.",
                ["002:FR-001", "002:FR-002", "002:FR-003", "002:US1-AS2", "002:US1-AS3", "002:US1-AS4", "002:SC-002"],
                actual);
            GoldenFiles.WriteAndFail(FileName, JsonSerializer.Serialize(golden, _json) + "\n");
        }

        var recorded = JsonSerializer.Deserialize<Golden>(GoldenFiles.Read(FileName), _json)
            ?? throw new InvalidOperationException($"Empty {FileName}");

        Assert.Equal(recorded.Cases.Select(c => c.Id), actual.Select(c => c.Id));
        var differences = recorded.Cases.Zip(actual)
            .Where(pair => pair.First != pair.Second)
            .Select(pair => $"{pair.First.Id}:\n  expected {pair.First}\n  actual   {pair.Second}")
            .ToList();
        Assert.True(differences.Count == 0, "Responses differ from R01:\n" + string.Join("\n", differences));
    }

    private static async Task<Response> SendToApi(Request request)
    {
        using var factory = new NorthgateApiFactory();
        using var client = factory.CreateClient();
        return await Send(client, request);
    }

    /// <summary>An unexpected exception, on a host that registers error handling as Program.cs does.</summary>
    private static async Task<Response> UnexpectedFailure()
    {
        // The environment is fixed, as in NorthgateApiFactory, so ASPNETCORE_ENVIRONMENT on the machine
        // cannot change how the error is rendered.
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.WebHost.UseTestServer();
        builder.Services.AddNorthgateErrorHandling();
        await using var app = builder.Build();
        app.UseNorthgateErrorHandling();
        app.MapGet("/test/throw", IResult () => throw new InvalidOperationException("secret connection string"));
        await app.StartAsync(TestContext.Current.CancellationToken);

        using var client = app.GetTestClient();
        return await Send(client, new Request("unexpected exception", "GET", "/test/throw"));
    }

    private static async Task<Response> Send(HttpClient client, Request request)
    {
        using var message = new HttpRequestMessage(new HttpMethod(request.Method), new Uri(request.Path, UriKind.Relative));
        if (request.Body is not null)
        {
            message.Content = new StringContent(request.Body, Encoding.UTF8, new MediaTypeHeaderValue("application/json"));
        }

        using var response = await client.SendAsync(message, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return new Response(
            request.Id,
            request.Method,
            request.Path,
            request.Body,
            (int)response.StatusCode,
            response.Content.Headers.ContentType?.ToString(),
            response.Headers.Location?.ToString(),
            body);
    }
}
