using Northgate.Policy.Contracts;
using Northgate.Policy.Domain;

namespace Northgate.Policy.Tests.Domain;

/// <summary>
/// 008:FR-004: a quote that needs review cannot be issued until approved, and a declined quote
/// cannot be issued; expiry and a passed start date are still reported first.
/// </summary>
public sealed class ReviewIssueRuleTests
{
    private static readonly IssueCase _valid = IssueCases.Get("IC-02");

    [Theory]
    [Trait("Spec", "008:FR-004")]
    [Trait("Spec", "008:US2-AS1")]
    [Trait("Spec", "008:US2-AS2")]
    [Trait("Spec", "008:US2-AS3")]
    [InlineData(QuoteReviewState.NotNeeded, null, null)]
    [InlineData(QuoteReviewState.Approved, null, null)]
    [InlineData(QuoteReviewState.Pending, "QUOTE_REVIEW_REQUIRED", "Quote Q-000001 needs review before a policy can be issued.")]
    [InlineData(QuoteReviewState.Declined, "QUOTE_REVIEW_DECLINED", "Quote Q-000001 was declined in review and cannot be issued.")]
    public void FR004_only_a_quote_without_review_or_approved_can_be_issued(QuoteReviewState review, string? code, string? message)
    {
        var error = IssueRules.CheckQuote(_valid.Quote with { Review = review }, _valid.Today);

        Assert.Equal(code is null ? null : new PolicyError(code, "quoteReference", message!), error);
    }

    [Fact]
    [Trait("Spec", "008:FR-004")]
    public void FR004_an_expired_quote_reports_expiry_before_review()
    {
        var expired = IssueCases.Get("IC-03");

        Assert.Equal("QUOTE_EXPIRED", IssueRules.CheckQuote(expired.Quote with { Review = QuoteReviewState.Pending }, expired.Today)?.Code);
    }
}
