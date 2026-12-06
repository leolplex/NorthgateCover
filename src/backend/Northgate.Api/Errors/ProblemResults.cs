using Northgate.Quoting.Contracts;

namespace Northgate.Api.Errors;

/// <summary>One entry of the Problem Details "errors" extension.</summary>
public sealed record ProblemError(string Code, string? Field, string Message);

/// <summary>RFC 9457 Problem Details with the errors extension (constitution Principle V).</summary>
public sealed record ProblemBody(string Type, string Title, int Status, string? Detail, IReadOnlyList<ProblemError> Errors);

/// <summary>The only way the API returns an error (contracts/error-codes.md).</summary>
public static class ProblemResults
{
    public const string ContentType = "application/problem+json";

    public const string RequestMalformed = "REQUEST_MALFORMED";
    public const string RequestMalformedMessage = "The request could not be read. Check the values and try again.";
    public const string NotFound = "NOT_FOUND";
    public const string NotFoundMessage = "The requested address does not exist.";
    public const string MethodNotAllowed = "METHOD_NOT_ALLOWED";
    public const string MethodNotAllowedMessage = "This action is not supported at this address.";
    public const string InternalError = "INTERNAL_ERROR";
    public const string InternalErrorMessage = "Something went wrong. Try again later.";

    private const string TypeBase = "https://northgate.example/problems/";

    /// <summary>400 listing every violated rule (FR-011).</summary>
    public static IResult Validation(IReadOnlyList<QuoteError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        var detail = errors.Count == 1 ? "1 field is invalid." : $"{errors.Count} fields are invalid.";
        return Problem(new ProblemBody(
            TypeBase + "validation",
            "The request has invalid fields.",
            StatusCodes.Status400BadRequest,
            detail,
            errors.Select(e => new ProblemError(e.Code, e.Field, e.Message)).ToArray()));
    }

    /// <summary>400 for a body that cannot be read; the only error, field null (EC-015).</summary>
    public static IResult Malformed() => Problem(new ProblemBody(
        TypeBase + "malformed",
        "The request could not be read.",
        StatusCodes.Status400BadRequest,
        null,
        [new ProblemError(RequestMalformed, null, RequestMalformedMessage)]));

    /// <summary>
    /// The body for a 404 or 405 the routing layer produced with no body; null for any other
    /// status, which keeps its own response.
    /// </summary>
    public static IResult? ForEmptyStatus(int status) => status switch
    {
        StatusCodes.Status404NotFound => Problem(new ProblemBody(
            TypeBase + "not-found", "Not found.", status, null, [new ProblemError(NotFound, null, NotFoundMessage)])),
        StatusCodes.Status405MethodNotAllowed => Problem(new ProblemBody(
            TypeBase + "method-not-allowed", "Method not allowed.", status, null, [new ProblemError(MethodNotAllowed, null, MethodNotAllowedMessage)])),
        _ => null,
    };

    /// <summary>500 with a generic body: no exception text or stack trace.</summary>
    public static IResult Internal() => Problem(new ProblemBody(
        TypeBase + "internal",
        "Unexpected error.",
        StatusCodes.Status500InternalServerError,
        null,
        [new ProblemError(InternalError, null, InternalErrorMessage)]));

    private static IResult Problem(ProblemBody body) =>
        Results.Json(body, contentType: ContentType, statusCode: body.Status);
}
