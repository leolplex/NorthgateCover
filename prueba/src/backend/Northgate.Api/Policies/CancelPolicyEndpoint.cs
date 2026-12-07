using Northgate.Api.Errors;
using Northgate.Policy.Contracts;

namespace Northgate.Api.Policies;

/// <summary>
/// POST /api/policies/{policyNumber}/cancellation: the Policy module checks and cancels the
/// policy (005); this endpoint maps the result to HTTP.
/// </summary>
public static class CancelPolicyEndpoint
{
    public static IEndpointRouteBuilder MapCancelPolicy(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/policies/{policyNumber}/cancellation", Handle)
            .WithName("cancelPolicy")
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
        CancelPolicyRequestDto request,
        IPolicyModule policies,
        CancellationToken cancellationToken)
    {
        var result = await policies.CancelPolicyAsync(
            new CancelPolicy(policyNumber, request.EffectiveDate, request.AgentName, request.Reason), cancellationToken);
        return result.Policy is { } policy
            ? TypedResults.Ok(PolicyDto.From(policy))
            : ProblemResults.ForPolicyChange(result.Failure!.Value, result.Errors);
    }
}
