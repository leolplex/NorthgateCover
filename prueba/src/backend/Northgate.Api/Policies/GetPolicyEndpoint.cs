using Northgate.Api.Errors;
using Northgate.Policy.Contracts;

namespace Northgate.Api.Policies;

/// <summary>GET /api/policies/{policyNumber}: the policy with its history (006), or 404.</summary>
public static class GetPolicyEndpoint
{
    public static IEndpointRouteBuilder MapGetPolicy(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/policies/{policyNumber}", Handle)
            .WithName("getPolicy")
            .Produces<PolicyDto>(StatusCodes.Status200OK)
            .Produces<ProblemBody>(StatusCodes.Status404NotFound, ProblemResults.ContentType)
            .Produces<ProblemBody>(StatusCodes.Status500InternalServerError, ProblemResults.ContentType);
        return app;
    }

    private static async Task<IResult> Handle(string policyNumber, IPolicyModule policies, CancellationToken cancellationToken) =>
        await policies.GetPolicyAsync(policyNumber, cancellationToken) is { } policy
            ? TypedResults.Ok(PolicyDto.From(policy))
            : ProblemResults.PolicyNotFound();
}
