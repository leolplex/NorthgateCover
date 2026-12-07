using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Northgate.BuildingBlocks.Calendar;
using Northgate.Quoting.Application;
using Northgate.Quoting.Domain;
using Northgate.Quoting.Infrastructure.Persistence;

namespace Northgate.Quoting.Infrastructure;

/// <summary>
/// The one Quoting type a host may use besides Contracts (002 AR-1, contracts/quoting-module.md).
/// The host registers TimeProvider before calling <see cref="AddQuotingModule"/>.
/// </summary>
public static class QuotingModuleRegistration
{
    /// <summary>
    /// Registers IQuotingModule with the business calendar (section BusinessCalendar), the
    /// review threshold (section Review), the validator, and QuotingDbContext on connection
    /// string Northgate (001 research R-05).
    /// </summary>
    public static IServiceCollection AddQuotingModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<BusinessCalendarOptions>(configuration.GetSection("BusinessCalendar"));
        // TryAdd: the host shares one calendar with the Policy module (003 research P-12).
        services.TryAddSingleton(sp => new BusinessCalendar(
            sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<IOptions<BusinessCalendarOptions>>().Value));
        services.AddSingleton<QuoteRequestValidator>();

        // Review:InsuredValueThreshold, checked when the host starts (008:FR-006).
        services.AddOptions<ReviewOptions>()
            .Bind(configuration.GetSection("Review"))
            .Validate(options => options.IsValid(), "Review:InsuredValueThreshold must be a positive amount with at most 2 decimals.")
            .ValidateOnStart();
        services.AddSingleton(sp => sp.GetRequiredService<IOptions<ReviewOptions>>().Value);

        services.AddDbContext<QuotingDbContext>(options =>
            options.UseSqlite(configuration.GetConnectionString("Northgate")));
        services.AddScoped<IQuoteStore, QuoteStore>();

        return services.AddQuotingApplication();
    }

    /// <summary>Applies Quoting's migrations, including the Quotes_NoUpdate trigger.</summary>
    public static void MigrateQuotingDatabase(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<QuotingDbContext>().Database.Migrate();
    }
}
