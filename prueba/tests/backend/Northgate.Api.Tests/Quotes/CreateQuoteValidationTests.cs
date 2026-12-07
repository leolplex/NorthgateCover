using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Northgate.Api.Tests.Infrastructure;
using Northgate.Quoting.Infrastructure.Persistence;

namespace Northgate.Api.Tests.Quotes;

/// <summary>
/// User Story 2: invalid input saves nothing and reports every problem on its field, with a
/// documented code, in the single error format. Every request here is invalid, so the
/// Quotes table must stay empty (FR-011).
/// </summary>
public sealed partial class CreateQuoteValidationTests : IDisposable
{
    private readonly NorthgateApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static object Valid(
        object? name = null, object? type = null, object? value = null, object? start = null) =>
        new
        {
            businessName = name ?? "Corner Books",
            businessType = type ?? "RETAIL_SHOP",
            insuredValue = value ?? 200_000.00m,
            startDate = start ?? "2026-12-05",
        };

    private async Task<JsonElement> PostInvalid(HttpContent content)
    {
        using var client = _factory.CreateClient();
        var response = await client.PostAsync(new Uri("/api/quotes", UriKind.Relative), content, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(0, CountQuotes());
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    private Task<JsonElement> PostInvalid(object body) => PostInvalid(JsonContent.Create(body));

    private static (string Code, string? Field, string Message)[] Errors(JsonElement problem) =>
        problem.GetProperty("errors").EnumerateArray()
            .Select(e => (e.GetProperty("code").GetString()!, e.GetProperty("field").GetString(), e.GetProperty("message").GetString()!))
            .ToArray();

    private int CountQuotes()
    {
        using var scope = _factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<QuotingDbContext>().Quotes.AsNoTracking().Count();
    }

    [GeneratedRegex(@"^\| `([A-Z_]+)` \|", RegexOptions.Multiline)]
    private static partial Regex CatalogCode();

    private static HashSet<string> DocumentedCodes()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "especificacion")))
        {
            dir = dir.Parent;
        }
        var catalog = File.ReadAllText(Path.Combine(dir!.FullName, "especificacion", "001-quote", "contracts", "error-codes.md"));
        return CatalogCode().Matches(catalog).Select(m => m.Groups[1].Value).ToHashSet();
    }

    [Fact]
    [Trait("Spec", "US2-AS1")]
    [Trait("Spec", "EC-001")]
    [Trait("Spec", "FR-005")]
    public async Task US2AS1_EC001_an_insured_value_of_9999_99_is_rejected_on_its_field()
    {
        var problem = await PostInvalid(Valid(value: 9_999.99m));

        Assert.Equal(
            [("INSURED_VALUE_OUT_OF_RANGE", "insuredValue", "The insured value must be between 10,000.00 and 2,000,000.00.")],
            Errors(problem));
    }

    [Fact]
    [Trait("Spec", "US2-AS2")]
    [Trait("Spec", "EC-007")]
    [Trait("Spec", "FR-006")]
    public async Task US2AS2_EC007_a_start_date_of_yesterday_names_the_allowed_window()
    {
        var problem = await PostInvalid(Valid(start: "2026-12-04"));

        Assert.Equal(
            [("START_DATE_OUT_OF_WINDOW", "startDate", "The start date must be between 2026-12-05 and 2027-02-03.")],
            Errors(problem));
    }

    [Fact]
    [Trait("Spec", "US2-AS3")]
    [Trait("Spec", "FR-011")]
    public async Task US2AS3_an_empty_name_and_3000000_are_both_reported_in_one_response()
    {
        var problem = await PostInvalid(Valid(name: "", value: 3_000_000.00m));

        Assert.Equal(
            [("BUSINESS_NAME_REQUIRED", "businessName"), ("INSURED_VALUE_OUT_OF_RANGE", "insuredValue")],
            Errors(problem).Select(e => (e.Code, e.Field)));
    }

    [Theory]
    [Trait("Spec", "SC-005")]
    [Trait("Spec", "EC-002")]
    [Trait("Spec", "EC-003")]
    [Trait("Spec", "EC-010")]
    [Trait("Spec", "EC-011")]
    [InlineData("EC-002 above the maximum", "insuredValue", "INSURED_VALUE_OUT_OF_RANGE")]
    [InlineData("EC-003 more than 2 decimals", "insuredValue", "INSURED_VALUE_TOO_PRECISE")]
    [InlineData("EC-003 zero", "insuredValue", "INSURED_VALUE_OUT_OF_RANGE")]
    [InlineData("EC-003 negative", "insuredValue", "INSURED_VALUE_OUT_OF_RANGE")]
    [InlineData("EC-010 whitespace name", "businessName", "BUSINESS_NAME_REQUIRED")]
    [InlineData("EC-010 201 characters", "businessName", "BUSINESS_NAME_TOO_LONG")]
    [InlineData("EC-011 unknown type", "businessType", "BUSINESS_TYPE_UNKNOWN")]
    [InlineData("EC-007 today plus 61", "startDate", "START_DATE_OUT_OF_WINDOW")]
    public async Task SC005_each_invalid_input_gives_its_field_error_and_saves_nothing(string edgeCase, string field, string code)
    {
        var body = edgeCase switch
        {
            "EC-002 above the maximum" => Valid(value: 2_000_000.01m),
            "EC-003 more than 2 decimals" => Valid(value: 150_000.005m),
            "EC-003 zero" => Valid(value: 0m),
            "EC-003 negative" => Valid(value: -5_000m),
            "EC-010 whitespace name" => Valid(name: "   "),
            "EC-010 201 characters" => Valid(name: new string('a', 201)),
            "EC-011 unknown type" => Valid(type: "WAREHOUSE"),
            "EC-007 today plus 61" => Valid(start: "2027-02-04"),
            _ => throw new ArgumentOutOfRangeException(nameof(edgeCase)),
        };

        var problem = await PostInvalid(body);

        var error = Assert.Single(Errors(problem));
        Assert.Equal((code, field), (error.Code, error.Field));
    }

    [Fact]
    [Trait("Spec", "US2-AS4")]
    public async Task US2AS4_every_returned_code_is_documented_in_error_codes_md()
    {
        var documented = DocumentedCodes();
        var problem = await PostInvalid(new { businessName = (string?)null, businessType = (string?)null, insuredValue = (decimal?)null, startDate = (string?)null });

        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrEmpty(problem.GetProperty("type").GetString()));
        Assert.False(string.IsNullOrEmpty(problem.GetProperty("title").GetString()));
        var codes = Errors(problem).Select(e => e.Code).ToArray();
        Assert.Equal(["BUSINESS_NAME_REQUIRED", "BUSINESS_TYPE_REQUIRED", "INSURED_VALUE_REQUIRED", "START_DATE_REQUIRED"], codes);
        Assert.All(codes, code => Assert.Contains(code, documented));
    }

    [Theory]
    [Trait("Spec", "EC-015")]
    [Trait("Spec", "FR-011")]
    [InlineData("\"abc\"")]
    [InlineData("\"200000.00\"")] // a number written as text is still the wrong JSON type
    public async Task EC015_text_in_the_insured_value_is_REQUEST_MALFORMED_alone(string insuredValue)
    {
        using var content = new StringContent(
            "{\"businessName\":\"\",\"businessType\":\"RETAIL_SHOP\",\"insuredValue\":" + insuredValue + ",\"startDate\":\"2026-12-05\"}",
            Encoding.UTF8,
            "application/json");

        var problem = await PostInvalid(content);

        Assert.Equal([("REQUEST_MALFORMED", (string?)null)], Errors(problem).Select(e => (e.Code, e.Field)));
        Assert.Contains("REQUEST_MALFORMED", DocumentedCodes());
    }
}
