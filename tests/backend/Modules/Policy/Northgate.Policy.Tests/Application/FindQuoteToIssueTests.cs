using Microsoft.Extensions.DependencyInjection;
using Northgate.Policy.Contracts;
using Northgate.Quoting.Contracts;

namespace Northgate.Policy.Tests.Application;

/// <summary>
/// Looking up a quote to issue (003 FR-015, US3, research P-03; data-model.md "Quote status"),
/// on the same host and quote as the issue tests. Each case also issues the quote on the same
/// day and checks that blockedBy is exactly the first error the issue gets, so the lookup and
/// the issue cannot disagree.
/// </summary>
public sealed partial class IssuePolicyTests
{
    private Task<QuoteToIssueResult> Find(string? reference) =>
        With(services => services.GetRequiredService<IPolicyModule>().FindQuoteToIssueAsync(
            reference, TestContext.Current.CancellationToken));

    /// <summary>Issues the quote now and asserts its first error is the lookup's blockedBy.</summary>
    private async Task AssertIssueAgrees(QuoteToIssue found)
    {
        var issued = await Issue(found.Quote.Reference, "Luis");
        Assert.Equal(found.BlockedBy, issued.Errors.Count == 0 ? null : issued.Errors[0]);
        Assert.Equal(found.BlockedBy is null, issued.Policy is not null);
    }

    [Fact]
    [Trait("Spec", "003:FR-015")]
    [Trait("Spec", "003:US3-AS1")]
    public async Task A_valid_quote_is_found_as_created_with_status_valid_and_nothing_blocking()
    {
        var created = await CreateQuote();
        SetToday(2026, 12, 10);

        var found = Assert.IsType<QuoteToIssue>((await Find("Q-000001")).Quote);

        Assert.Equal(new QuoteToIssue(created, QuoteIssueStatus.Valid, null, null), found);
        await AssertIssueAgrees(found);
    }

    [Fact]
    [Trait("Spec", "003:FR-015")]
    [Trait("Spec", "003:US3-AS2")]
    public async Task A_quote_past_its_validity_is_expired()
    {
        await CreateQuote();
        SetToday(2027, 1, 5);

        var found = Assert.IsType<QuoteToIssue>((await Find("Q-000001")).Quote);

        Assert.Equal(QuoteIssueStatus.Expired, found.Status);
        Assert.Null(found.PolicyNumber);
        Assert.Equal(new PolicyError("QUOTE_EXPIRED", "quoteReference", "Quote Q-000001 expired on 2027-01-04. Create a new quote."), found.BlockedBy);
        await AssertIssueAgrees(found);
    }

    [Fact]
    [Trait("Spec", "003:FR-015")]
    [Trait("Spec", "003:FR-018")]
    public async Task A_valid_quote_whose_start_has_passed_says_so_before_issuing()
    {
        await CreateQuote(startDate: "2026-12-05");
        SetToday(2026, 12, 20);

        var found = Assert.IsType<QuoteToIssue>((await Find("Q-000001")).Quote);

        Assert.Equal(QuoteIssueStatus.Valid, found.Status);
        Assert.Equal(
            new PolicyError("QUOTE_START_DATE_PASSED", "quoteReference", "The start date of quote Q-000001, 2026-12-05, has passed. Create a new quote."),
            found.BlockedBy);
        await AssertIssueAgrees(found);
    }

    [Fact]
    [Trait("Spec", "003:FR-015")]
    [Trait("Spec", "003:US3-AS3")]
    public async Task An_issued_quote_is_issued_with_its_policy_number_even_after_its_validity()
    {
        await CreateQuote();
        SetToday(2026, 12, 10);
        await Issue("Q-000001");
        SetToday(2027, 3, 1);

        var found = Assert.IsType<QuoteToIssue>((await Find("Q-000001")).Quote);

        Assert.Equal(QuoteIssueStatus.Issued, found.Status);
        Assert.Equal("P-000001", found.PolicyNumber);
        Assert.Equal(
            new PolicyError("QUOTE_ALREADY_ISSUED", "quoteReference", "Quote Q-000001 has already been issued as policy P-000001."),
            found.BlockedBy);
        await AssertIssueAgrees(found);
    }

    [Theory]
    [Trait("Spec", "003:FR-015")]
    [Trait("Spec", "003:US3-AS4")]
    [Trait("Spec", "003:EC-006")]
    [InlineData("Q-999999")]
    [InlineData("ABC")]
    [InlineData("")]
    [InlineData(null)]
    public async Task An_unknown_reference_finds_nothing(string? reference)
    {
        await CreateQuote();

        Assert.Null((await Find(reference)).Quote);
    }

    [Theory]
    [Trait("Spec", "003:EC-006")]
    [InlineData("q-000001")]
    [InlineData("  Q-000001 ")]
    public async Task A_reference_is_trimmed_and_matched_ignoring_case(string reference)
    {
        var created = await CreateQuote();

        Assert.Equal(created, (await Find(reference)).Quote?.Quote);
    }
}
