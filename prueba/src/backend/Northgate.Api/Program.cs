using System.Text.Json;
using System.Text.Json.Serialization;
using Northgate.Api.Errors;
using Northgate.Api.Infrastructure;
using Northgate.Api.Policies;
using Northgate.Api.Quotes;
using Northgate.Policy.Infrastructure;
using Northgate.Quoting.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Business clock: the host picks the clock; every "now" goes through TimeProvider and the
// Quoting module's business calendar (R-07).
var fixedNow = builder.Configuration.GetValue<DateTimeOffset?>("BusinessCalendar:FixedNow");
if (builder.Environment.IsDevelopment() && fixedNow is not null)
{
    builder.Services.AddSingleton<TimeProvider>(new FixedTimeProvider(fixedNow.Value));
}
else
{
    builder.Services.AddSingleton(TimeProvider.System);
}

// The Quoting module: business calendar, validation, use cases and its SQLite tables.
builder.Services.AddQuotingModule(builder.Configuration);

// The Policy module, after Quoting: it reads quotes through IQuotingModule (003 research P-12).
builder.Services.AddPolicyModule(builder.Configuration);

builder.Services.AddNorthgateErrorHandling();
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper));
    // The web defaults read "200000.00" (text) as a number; the contract types it as a number,
    // so text there is the wrong JSON type: REQUEST_MALFORMED (EC-015).
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});

var app = builder.Build();

// Apply migrations (including the Quotes_NoUpdate trigger) before serving requests, Quoting's
// first, then Policy's tables, unique index and append-only triggers.
app.Services.MigrateQuotingDatabase();
app.Services.MigratePolicyDatabase();

app.UseNorthgateErrorHandling();
app.MapOpenApi();
app.MapQuoteOptions();
app.MapCreateQuote();
app.MapSearchQuotes();
app.MapQuoteToIssue();
app.MapReviewQuote();
app.MapPolicyOptions();
app.MapIssuePolicy();
app.MapEndorsePolicy();
app.MapCancelPolicy();
app.MapGetPolicy();
app.MapSearchPolicies();

app.Run();

/// <summary>Entry point, public for WebApplicationFactory in the API tests.</summary>
public partial class Program;
