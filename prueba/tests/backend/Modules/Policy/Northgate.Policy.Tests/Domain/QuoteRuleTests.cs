using Northgate.Policy.Contracts;
using Northgate.Policy.Domain;

namespace Northgate.Policy.Tests.Domain;

/// <summary>
/// A quote can be issued up to its validity date and not after its start date, judged on the
/// business day in Madrid; when both are broken only expiry is reported (003 FR-003, FR-018,
/// FR-019, EC-001, EC-004, EC-012).
/// </summary>
public sealed class QuoteRuleTests
{
    private static readonly string[] _quoteCodes = ["QUOTE_EXPIRED", "QUOTE_START_DATE_PASSED"];

    public static TheoryData<string> Cases => IssueCases.AllIds;

    [Theory]
    [MemberData(nameof(Cases))]
    [Trait("Spec", "003:FR-003")]
    [Trait("Spec", "003:FR-018")]
    [Trait("Spec", "003:FR-019")]
    [Trait("Spec", "003:EC-001")]
    [Trait("Spec", "003:EC-004")]
    [Trait("Spec", "003:EC-012")]
    public void Each_issue_case_breaks_its_quote_rule_or_none(string id)
    {
        var @case = IssueCases.Get(id);

        var error = IssueRules.CheckQuote(@case.Quote, @case.Today);

        Assert.Equal(@case.Errors.Where(_quoteCodes.Contains).SingleOrDefault(), error?.Code);
    }

    [Fact]
    [Trait("Spec", "003:FR-003")]
    [Trait("Spec", "003:FR-018")]
    public void Refusals_carry_the_catalogue_messages_with_the_quotes_values()
    {
        var expired = IssueCases.Get("IC-03");
        var startPassed = IssueCases.Get("IC-05");

        Assert.Equal(
            new PolicyError("QUOTE_EXPIRED", "quoteReference", "Quote Q-000001 expired on 2027-01-04. Create a new quote."),
            IssueRules.CheckQuote(expired.Quote, expired.Today));
        Assert.Equal(
            new PolicyError("QUOTE_START_DATE_PASSED", "quoteReference", "The start date of quote Q-000001, 2026-12-19, has passed. Create a new quote."),
            IssueRules.CheckQuote(startPassed.Quote, startPassed.Today));
    }

    [Fact]
    [Trait("Spec", "003:EC-001")]
    public void Validity_is_judged_on_the_business_day_in_Madrid_not_in_UTC()
    {
        var quote = IssueCases.Get("IC-02").Quote;  // valid until 2027-01-04

        // 23:59 on 2027-01-04 in Madrid: still valid.
        var lastMinute = new DateTimeOffset(2027, 1, 4, 23, 59, 0, TimeSpan.FromHours(1));
        // 00:30 on 2027-01-05 in Madrid is 23:30 on 2027-01-04 in UTC: expired all the same.
        var afterMidnight = new DateTimeOffset(2027, 1, 5, 0, 30, 0, TimeSpan.FromHours(1));

        Assert.Null(IssueRules.CheckQuote(quote, IssueCases.Calendar.BusinessDateOf(lastMinute)));
        Assert.Equal("QUOTE_EXPIRED", IssueRules.CheckQuote(quote, IssueCases.Calendar.BusinessDateOf(afterMidnight))?.Code);
    }
}
