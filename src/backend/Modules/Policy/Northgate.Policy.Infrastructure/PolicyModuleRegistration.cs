using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Northgate.BuildingBlocks.Calendar;
using Northgate.Policy.Application;
using Northgate.Policy.Infrastructure.Persistence;

namespace Northgate.Policy.Infrastructure;

/// <summary>
/// The one Policy type a host may use besides Contracts (002 AR-1, 003 contracts/policy-module.md).
/// The host registers TimeProvider and calls AddQuotingModule before <see cref="AddPolicyModule"/>.
/// </summary>
public static class PolicyModuleRegistration
{
    /// <summary>
    /// Registers IPolicyModule, the business calendar (section BusinessCalendar; TryAdd, so the
    /// host shares one calendar with Quoting, research P-12) and PolicyDbContext on connection
    /// string Northgate.
    /// </summary>
    public static IServiceCollection AddPolicyModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<BusinessCalendarOptions>(configuration.GetSection("BusinessCalendar"));
        services.TryAddSingleton(sp => new BusinessCalendar(
            sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<IOptions<BusinessCalendarOptions>>().Value));

        services.AddDbContext<PolicyDbContext>(options =>
            options.UseSqlite(configuration.GetConnectionString("Northgate")));
        services.AddScoped<IPolicyStore, PolicyStore>();

        return services.AddPolicyApplication();
    }

    /// <summary>Applies Policy's migrations: its tables, unique index and append-only triggers.</summary>
    public static void MigratePolicyDatabase(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<PolicyDbContext>().Database.Migrate();
    }
}
