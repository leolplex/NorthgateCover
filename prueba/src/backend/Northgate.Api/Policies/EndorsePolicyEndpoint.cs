using Northgate.Api.Errors;
using Northgate.Policy.Contracts;

namespace Northgate.Api.Policies;

/// <summary>
/// POST /api/policies/{policyNumber}/endorsements: the Policy module checks and endorses the
/// policy (004); this endpoint maps the result to HTTP.
/// </summary>
public static class EndorsePolicyEndpoint
{
    public static IEndpointRouteBuilder MapEndorsePolicy(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/policies/{policyNumber}/endorsements", Handle)
            .WithName("endorsePolicy")
            .Produces<PolicyDto>(StatusCodes.Status200OK)
            .Produces<ProblemBody>(StatusCodes.Status400BadRequest, ProblemResults.ContentType)
            .Produces<ProblemBody>(StatusCodes.Status404NotFound, ProblemResults.ContentType)
            .Produces<ProblemBody>(StatusCodes.Status409Conflict, ProblemResults.ContentType)
            .Produces<ProblemBody>(StatusCodes.Status422UnprocessableEntity, ProblemResults.ContentType)
            .Produces<ProblemBody>(StatusCodes.Status500InternalServerError, ProblemResults.ContentType);
        return app;
    }

    private static async Task<IResult> Handle(
        string policyNumber,
        EndorsePolicyRequestDto request,
        IPolicyModule policies,
        CancellationToken cancellationToken)
    {
        var result = await policies.EndorsePolicyAsync(
            new EndorsePolicy(policyNumber, request.InsuredValue, request.EffectiveDate, request.AgentName), cancellationToken);
        return result.Policy is { } policy
            ? TypedResults.Ok(PolicyDto.From(policy))
            : ProblemResults.ForPolicyChange(result.Failure!.Value, result.Errors);
    }
}
