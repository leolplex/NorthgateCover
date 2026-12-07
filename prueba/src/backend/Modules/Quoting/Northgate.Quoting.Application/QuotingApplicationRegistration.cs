using Microsoft.Extensions.DependencyInjection;
using Northgate.Quoting.Contracts;

namespace Northgate.Quoting.Application;

/// <summary>Registers the Quoting use cases. Called by QuotingModuleRegistration (Infrastructure).</summary>
public static class QuotingApplicationRegistration
{
    public static IServiceCollection AddQuotingApplication(this IServiceCollection services)
    {
        services.AddScoped<IQuotingModule, QuotingModule>();
        return services;
    }
}
