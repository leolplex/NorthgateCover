using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Northgate.Api.Errors;
using Northgate.Api.Infrastructure;
using Northgate.Domain.Calendar;
using Northgate.Domain.Quotes;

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

builder.Services.AddNorthgateErrorHandling();
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper));
});

var app = builder.Build();

app.UseNorthgateErrorHandling();
app.MapOpenApi();

app.Run();

/// <summary>Entry point, public for WebApplicationFactory in the API tests.</summary>
public partial class Program;
