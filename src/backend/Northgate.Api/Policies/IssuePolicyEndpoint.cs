using Northgate.Api.Errors;
using Northgate.Policy.Contracts;

namespace Northgate.Api.Policies;

/// <summary>
/// POST /api/policies: the Policy module checks the request and the quote, then issues and
/// saves the policy (003 FR-001..FR-019); this endpoint maps the result to HTTP (research P-09).
/// </summary>
public static class IssuePolicyEndpoint
{
    public static IEndpointRouteBuilder MapIssuePolicy(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/policies", Handle)
            .WithName("issuePolicy")
            .Produces<PolicyDto>(StatusCodes.Status201Created)
            .Produces<ProblemBody>(StatusCodes.Status400BadRequest, ProblemResults.ContentType)
            .Produces<ProblemBody>(StatusCodes.Status409Conflict, ProblemResults.ContentType)
            .Produces<ProblemBody>(StatusCodes.Status422UnprocessableEntity, ProblemResults.ContentType)
            .Produces<ProblemBody>(StatusCodes.Status500InternalServerError, ProblemResults.ContentType);
        return app;
    }

    private static async Task<IResult> Handle(
        IssuePolicyRequestDto request,
        IPolicyModule policies,
        CancellationToken cancellationToken)
    {
        var result = await policies.IssuePolicyAsync(new IssuePolicy(request.QuoteReference, request.AgentName), cancellationToken);
        if (result.Policy is not { } policy)
        {
            return ProblemResults.ForPolicy(result.Failure!.Value, result.Errors);
        }

        // Reading a policy back is R05, so no Location header.
        return TypedResults.Created((string?)null, PolicyDto.From(policy));
    }
}
