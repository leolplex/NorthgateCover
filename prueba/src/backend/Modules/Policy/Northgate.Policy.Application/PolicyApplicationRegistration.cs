using Microsoft.Extensions.DependencyInjection;
using Northgate.Policy.Contracts;
using Northgate.Quoting.Contracts;

namespace Northgate.Policy.Application;

/// <summary>Registers the Policy use cases. Called by PolicyModuleRegistration (Infrastructure).</summary>
public static class PolicyApplicationRegistration
{
    public static IServiceCollection AddPolicyApplication(this IServiceCollection services)
    {
        // Policy reads quotes through Quoting's contract: fail at startup, not on the first issue
        // request, when it is missing (003 research P-12).
        if (!services.Any(descriptor => descriptor.ServiceType == typeof(IQuotingModule)))
        {
            throw new InvalidOperationException("Call AddQuotingModule before AddPolicyModule (003 research P-12).");
        }

        services.AddScoped<IPolicyModule, PolicyModule>();
        return services;
    }
}
