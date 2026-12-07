using Northgate.Policy.Contracts;

namespace Northgate.Api.Policies;

/// <summary>Limits the issue form needs (003 contracts/openapi.yaml PolicyOptions).</summary>
public sealed record PolicyOptionsDto(int AgentNameMaxLength);

/// <summary>
/// GET /api/policy-options: the agent-name limit, so the browser never hard-codes it
/// (003 FR-010, EC-011). The value comes from the Policy module.
/// </summary>
public static class PolicyOptionsEndpoint
{
    public static IEndpointRouteBuilder MapPolicyOptions(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/policy-options", Handle)
            .WithName("getPolicyOptions")
            .Produces<PolicyOptionsDto>(StatusCodes.Status200OK);
        return app;
    }

    private static PolicyOptionsDto Handle(IPolicyModule policies) =>
        new(policies.GetPolicyOptions().AgentNameMaxLength);
}
