using Microsoft.AspNetCore.Mvc;
using Northgate.Api.Errors;
using Northgate.Policy.Contracts;

namespace Northgate.Api.Policies;

/// <summary>GET /api/policies: search policies by number or business name and status (007).</summary>
public static class SearchPoliciesEndpoint
{
    public static IEndpointRouteBuilder MapSearchPolicies(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/policies", Handle)
            .WithName("searchPolicies")
            .Produces<PolicySearchPageDto>(StatusCodes.Status200OK)
            .Produces<ProblemBody>(StatusCodes.Status400BadRequest, ProblemResults.ContentType)
            .Produces<ProblemBody>(StatusCodes.Status500InternalServerError, ProblemResults.ContentType);
        return app;
    }

    private static async Task<IResult> Handle(
        [FromQuery] string? q,
        [FromQuery] string? status,
        [FromQuery] string? page,
        [FromQuery] string? pageSize,
        IPolicyModule policies,
        CancellationToken cancellationToken)
    {
        var result = await policies.SearchPoliciesAsync(new PolicySearch(q, status, page, pageSize), cancellationToken);
        return result.Page is { } found
            ? TypedResults.Ok(PolicySearchPageDto.From(found))
            : ProblemResults.SearchInvalid(result.Errors);
    }
}
