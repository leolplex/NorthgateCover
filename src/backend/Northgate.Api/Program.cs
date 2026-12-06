using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Northgate.Api.Errors;
using Northgate.Api.Infrastructure;
using Northgate.Api.Quotes;
using Northgate.BuildingBlocks.Calendar;
using Northgate.Quoting.Application;
using Northgate.Quoting.Domain;
using Northgate.Quoting.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Business clock: every "now" goes through TimeProvider and the business calendar (R-07).
builder.Services.Configure<BusinessCalendarOptions>(builder.Configuration.GetSection("BusinessCalendar"));
var fixedNow = builder.Configuration.GetValue<DateTimeOffset?>("BusinessCalendar:FixedNow");
if (builder.Environment.IsDevelopment() && fixedNow is not null)
{
    builder.Services.AddSingleton<TimeProvider>(new FixedTimeProvider(fixedNow.Value));
}
else
{
    builder.Services.AddSingleton(TimeProvider.System);
}
builder.Services.AddSingleton(sp => new BusinessCalendar(
    sp.GetRequiredService<TimeProvider>(),
    sp.GetRequiredService<IOptions<BusinessCalendarOptions>>().Value));
builder.Services.AddSingleton<QuoteRequestValidator>();
// Temporary until QuotingModuleRegistration (002 T022) calls it; AR-1 tests land after that.
builder.Services.AddQuotingApplication();
builder.Services.AddScoped<IQuoteStore, QuoteStore>();

// SQLite through EF Core, money as integer cents (research R-05).
builder.Services.AddDbContext<QuotingDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Northgate")));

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

// Apply migrations (including the Quotes_NoUpdate trigger) before serving requests.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<QuotingDbContext>().Database.Migrate();
}

app.UseNorthgateErrorHandling();
app.MapOpenApi();
app.MapQuoteOptions();
app.MapCreateQuote();

app.Run();

/// <summary>Entry point, public for WebApplicationFactory in the API tests.</summary>
public partial class Program;
