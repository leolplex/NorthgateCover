using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Northgate.Api.Errors;
using Northgate.Quoting.Contracts;

namespace Northgate.Api.Tests.Errors;

/// <summary>
/// The single error format (constitution Principle V), exercised through test-only endpoints
/// on a host that registers error handling exactly as Program.cs does.
/// </summary>
public sealed class ErrorFormatTests : IAsyncLifetime
{
    private WebApplication? _app;
    private HttpClient? _client;

    private HttpClient Client => _client ?? throw new InvalidOperationException("Not started.");

    public sealed record Probe(decimal? Value);

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddNorthgateErrorHandling();
        _app = builder.Build();
        _app.UseNorthgateErrorHandling();

        _app.MapGet("/test/validation", () => ProblemResults.Validation(
        [
            new QuoteError("BUSINESS_NAME_REQUIRED", "businessName", "Enter the business name."),
            new QuoteError("INSURED_VALUE_OUT_OF_RANGE", "insuredValue", "The insured value must be between 10,000.00 and 2,000,000.00."),
        ]));
        _app.MapPost("/test/body", (Probe probe) => Results.Ok(probe));
        _app.MapGet("/test/throw", IResult () => throw new InvalidOperationException("secret connection string"));

        await _app.StartAsync(TestContext.Current.CancellationToken);
        _client = _app.GetTestClient();
    }

    public async ValueTask DisposeAsync()
    {
        _client?.Dispose();
        if (_app is not null) { await _app.DisposeAsync(); }
    }

    private static async Task<JsonElement> ReadProblem(HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    [Fact]
    [Trait("Spec", "FR-011")]
    [Trait("Spec", "US2-AS4")]
    public async Task FR011_US2AS4_validation_errors_are_problem_details_with_coded_errors()
    {
        var response = await Client.GetAsync(new Uri("/test/validation", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadProblem(response);
        Assert.Equal("https://northgate.example/problems/validation", problem.GetProperty("type").GetString());
        Assert.Equal("The request has invalid fields.", problem.GetProperty("title").GetString());
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        Assert.Equal("2 fields are invalid.", problem.GetProperty("detail").GetString());
        var errors = problem.GetProperty("errors").EnumerateArray().ToArray();
        Assert.Equal(2, errors.Length);
        Assert.Equal("BUSINESS_NAME_REQUIRED", errors[0].GetProperty("code").GetString());
        Assert.Equal("businessName", errors[0].GetProperty("field").GetString());
        Assert.Equal("Enter the business name.", errors[0].GetProperty("message").GetString());
    }

    [Theory]
    [Trait("Spec", "EC-015")]
    [Trait("Spec", "FR-011")]
    [Trait("Spec", "010:FR-004")]
    [Trait("Spec", "010:US1-AS3")]
    [InlineData("{\"value\":\"abc\"}")]
    [InlineData("{\"value\":")]
    [InlineData("not json")]
    public async Task EC015_an_unreadable_body_is_REQUEST_MALFORMED_alone(string body)
    {
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        var response = await Client.PostAsync(new Uri("/test/body", UriKind.Relative), content, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadProblem(response);
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        var error = Assert.Single(problem.GetProperty("errors").EnumerateArray());
        Assert.Equal("REQUEST_MALFORMED", error.GetProperty("code").GetString());
        Assert.Equal(JsonValueKind.Null, error.GetProperty("field").ValueKind);
        Assert.Equal("The request could not be read. Check the values and try again.", error.GetProperty("message").GetString());
    }

    [Theory]
    [Trait("Spec", "US2-AS4")]
    [Trait("Spec", "010:FR-004")]
    [Trait("Spec", "010:US1-AS3")]
    [InlineData("GET", "/test/nowhere", 404, "NOT_FOUND", "The requested address does not exist.")]
    [InlineData("DELETE", "/test/body", 405, "METHOD_NOT_ALLOWED", "This action is not supported at this address.")]
    public async Task US2AS4_an_unknown_path_or_method_is_problem_details_too(string method, string path, int status, string code, string message)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), new Uri(path, UriKind.Relative));

        var response = await Client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(status, (int)response.StatusCode);
        var problem = await ReadProblem(response);
        Assert.Equal(status, problem.GetProperty("status").GetInt32());
        var error = Assert.Single(problem.GetProperty("errors").EnumerateArray());
        Assert.Equal(code, error.GetProperty("code").GetString());
        Assert.Equal(JsonValueKind.Null, error.GetProperty("field").ValueKind);
        Assert.Equal(message, error.GetProperty("message").GetString());
    }

    [Fact]
    [Trait("Spec", "US2-AS4")]
    [Trait("Spec", "010:FR-004")]
    [Trait("Spec", "010:US1-AS3")]
    public async Task US2AS4_an_unexpected_exception_is_a_generic_500_without_internal_detail()
    {
        var response = await Client.GetAsync(new Uri("/test/throw", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var raw = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.DoesNotContain("secret", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("InvalidOperationException", raw, StringComparison.Ordinal);
        Assert.DoesNotContain(" at ", raw, StringComparison.Ordinal);
        var problem = JsonElement.Parse(raw);
        Assert.Equal(500, problem.GetProperty("status").GetInt32());
        var error = Assert.Single(problem.GetProperty("errors").EnumerateArray());
        Assert.Equal("INTERNAL_ERROR", error.GetProperty("code").GetString());
        Assert.Equal("Something went wrong. Try again later.", error.GetProperty("message").GetString());
    }
}
