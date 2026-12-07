using Northgate.Policy.Contracts;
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
        return Problem(new ProblemBody(
            TypeBase + "validation",
            "The request has invalid fields.",
            StatusCodes.Status400BadRequest,
            InvalidFieldsDetail(errors.Count),
            errors.Select(e => new ProblemError(e.Code, e.Field, e.Message)).ToArray()));
    }

    /// <summary>
    /// A refused issue (003 research P-09): field errors 400, with any quote error; an already
    /// issued quote 409; an unknown, expired or past-start quote 422. The status comes from the
    /// failure kind, never from the codes.
    /// </summary>
    public static IResult ForPolicy(IssueFailure failure, IReadOnlyList<PolicyError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        var problems = errors.Select(e => new ProblemError(e.Code, e.Field, e.Message)).ToArray();
        return failure switch
        {
            IssueFailure.Invalid => Problem(new ProblemBody(
                TypeBase + "validation",
                "The request has invalid fields.",
                StatusCodes.Status400BadRequest,
                InvalidFieldsDetail(problems.Length),
                problems)),
            IssueFailure.AlreadyIssued => Problem(new ProblemBody(
                TypeBase + "quote-already-issued",
                "The quote has already been issued.",
                StatusCodes.Status409Conflict,
                null,
                problems)),
            IssueFailure.QuoteNotFound or IssueFailure.NotIssuable => Problem(new ProblemBody(
                TypeBase + "quote-not-issuable",
                "The quote cannot be issued.",
                StatusCodes.Status422UnprocessableEntity,
                null,
                problems)),
            _ => throw new ArgumentOutOfRangeException(nameof(failure), failure, "Unknown issue failure."),
        };
    }

    /// <summary>
    /// A refused change, endorsement or cancellation (004, 005 error-codes.md): field errors
    /// 400, unknown policy 404, a concurrent change 409, a rule 422. The status comes from the
    /// failure kind.
    /// </summary>
    public static IResult ForPolicyChange(EndorseFailure failure, IReadOnlyList<PolicyError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        var problems = errors.Select(e => new ProblemError(e.Code, e.Field, e.Message)).ToArray();
        return failure switch
        {
            EndorseFailure.Invalid => Problem(new ProblemBody(
                TypeBase + "validation",
                "The request has invalid fields.",
                StatusCodes.Status400BadRequest,
                InvalidFieldsDetail(problems.Length),
                problems)),
            EndorseFailure.PolicyNotFound => Problem(new ProblemBody(
                TypeBase + "policy-not-found",
                "Policy not found.",
                StatusCodes.Status404NotFound,
                null,
                problems)),
            EndorseFailure.ChangedConcurrently => Problem(new ProblemBody(
                TypeBase + "policy-changed",
                "The policy was changed by another request.",
                StatusCodes.Status409Conflict,
                null,
                problems)),
            EndorseFailure.NotEndorsable => Problem(new ProblemBody(
                TypeBase + "policy-not-changeable",
                "The policy cannot be changed.",
                StatusCodes.Status422UnprocessableEntity,
                null,
                problems)),
            _ => throw new ArgumentOutOfRangeException(nameof(failure), failure, "Unknown policy change failure."),
        };
    }

    /// <summary>
    /// A refused review (008 error-codes.md): field errors 400, unknown quote 404 (as the
    /// lookup), already reviewed 409, expired or not needing review 422.
    /// </summary>
    public static IResult ForReview(ReviewFailure failure, IReadOnlyList<QuoteError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        var problems = errors.Select(e => new ProblemError(e.Code, e.Field, e.Message)).ToArray();
        return failure switch
        {
            ReviewFailure.Invalid => Validation(errors),
            ReviewFailure.QuoteNotFound => QuoteNotFound(),
            ReviewFailure.AlreadyReviewed => Problem(new ProblemBody(
                TypeBase + "quote-already-reviewed",
                "The quote has already been reviewed.",
                StatusCodes.Status409Conflict,
                null,
                problems)),
            ReviewFailure.NotReviewable => Problem(new ProblemBody(
                TypeBase + "quote-not-reviewable",
                "The quote cannot be reviewed.",
                StatusCodes.Status422UnprocessableEntity,
                null,
                problems)),
            _ => throw new ArgumentOutOfRangeException(nameof(failure), failure, "Unknown review failure."),
        };
    }

    /// <summary>400 for invalid search parameters (007), every one listed.</summary>
    public static IResult SearchInvalid(IReadOnlyList<PolicyError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        return Problem(new ProblemBody(
            TypeBase + "validation",
            "The request has invalid fields.",
            StatusCodes.Status400BadRequest,
            InvalidFieldsDetail(errors.Count),
            errors.Select(e => new ProblemError(e.Code, e.Field, e.Message)).ToArray()));
    }

    /// <summary>404 for a policy lookup that finds nothing (006, POLICY_NOT_FOUND).</summary>
    public static IResult PolicyNotFound() => Problem(new ProblemBody(
        TypeBase + "policy-not-found",
        "Policy not found.",
        StatusCodes.Status404NotFound,
        null,
        [new ProblemError(PolicyErrorCode.PolicyNotFound, null, PolicyErrorCode.Messages.PolicyNotFound)]));

    /// <summary>404 for a lookup that finds no quote; field null (003 error-codes.md QUOTE_NOT_FOUND).</summary>
    public static IResult QuoteNotFound() => Problem(new ProblemBody(
        TypeBase + "quote-not-found",
        "Quote not found.",
        StatusCodes.Status404NotFound,
        null,
        [new ProblemError(PolicyErrorCode.QuoteNotFound, null, PolicyErrorCode.Messages.QuoteNotFound)]));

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

    // One validation problem type, one detail wording, for quotes and policies alike.
    private static string InvalidFieldsDetail(int count) =>
        count == 1 ? "1 field is invalid." : $"{count} fields are invalid.";

    private static IResult Problem(ProblemBody body) =>
        Results.Json(body, contentType: ContentType, statusCode: body.Status);
}
