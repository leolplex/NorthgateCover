using System.Globalization;
using System.Text.Json;
using Northgate.BuildingBlocks.Rating;
using Northgate.Policy.Contracts;
using Northgate.Policy.Domain;
using PolicyEntity = Northgate.Policy.Domain.Policy;

namespace Northgate.Policy.Tests.Domain;

/// <summary>
/// Policy.Issue applies the issue rules (003 research P-07): every agent-name error plus the
/// first quote error. A policy issued from a quote copies its cover, term and premium, and
/// records version 1 and the issue movement with who, when and why.
/// </summary>
public sealed class PolicyIssueTests
{
    public static TheoryData<string> Cases => IssueCases.AllIds;

    [Theory]
    [MemberData(nameof(Cases))]
    [Trait("Spec", "003:FR-002")]
    [Trait("Spec", "003:FR-003")]
    [Trait("Spec", "003:FR-010")]
    [Trait("Spec", "003:FR-018")]
    [Trait("Spec", "003:FR-019")]
    [Trait("Spec", "003:EC-001")]
    [Trait("Spec", "003:EC-004")]
    [Trait("Spec", "003:EC-005")]
    [Trait("Spec", "003:EC-011")]
    [Trait("Spec", "003:EC-012")]
    public void Each_issue_case_gives_its_errors_or_a_policy(string id)
    {
        var @case = IssueCases.Get(id);

        var decision = PolicyEntity.Issue(@case.Quote, @case.AgentName, @case.Now, IssueCases.Calendar);

        Assert.Equal(@case.Errors, decision.Errors.Select(error => error.Code));
        if (@case.Errors.Count > 0)
        {
            Assert.Null(decision.Policy);
            return;
        }

        var policy = Assert.IsType<PolicyEntity>(decision.Policy);
        Assert.Equal(@case.StartDate, policy.StartDate);
        Assert.Equal(@case.TermEndDate, policy.TermEndDate);
        Assert.Equal(@case.RecordedBy, Assert.Single(policy.Movements).RecordedBy);
    }

    [Fact]
    [Trait("Spec", "003:FR-006")]
    [Trait("Spec", "003:FR-008")]
    [Trait("Spec", "003:FR-009")]
    [Trait("Spec", "003:FR-011")]
    [Trait("Spec", "003:FR-014")]
    [Trait("Spec", "003:EC-010")]
    public void A_policy_copies_the_quote_and_records_version_1_and_the_issue_movement()
    {
        var @case = IssueCases.Get("IC-01");

        var policy = Assert.IsType<PolicyEntity>(
            PolicyEntity.Issue(@case.Quote, @case.AgentName, @case.Now, IssueCases.Calendar).Policy);

        Assert.Equal("Q-000001", policy.QuoteReference);
        Assert.Equal("Corner Books", policy.BusinessName);
        Assert.Equal(BusinessType.RetailShop, policy.BusinessType);
        Assert.Equal(new DateOnly(2027, 1, 15), policy.StartDate);
        Assert.Equal(new DateOnly(2028, 1, 14), policy.TermEndDate);
        Assert.Equal(@case.Now, policy.IssuedAt);
        Assert.Equal(new DateOnly(2026, 12, 10), policy.IssuedOn);
        Assert.Null(policy.Number);

        // EC-010: Active from issue, although cover starts on 2027-01-15.
        Assert.Equal(PolicyStatus.Active, policy.Status);
        Assert.Equal(420.00m, policy.PremiumInForce);
        Assert.Equal(200_000.00m, policy.InsuredValue);

        var version = Assert.Single(policy.Versions);
        Assert.Equal(1, version.Number);
        Assert.Equal(new DateOnly(2027, 1, 15), version.EffectiveDate);
        Assert.Equal(200_000.00m, version.InsuredValue);
        Assert.Equal(new PremiumBreakdown(420.00m, 0.00m, 0.00m, 420.00m), version.Breakdown);

        var movement = Assert.Single(policy.Movements);
        Assert.Equal(PremiumMovementType.Issue, movement.Type);
        Assert.Equal(1, movement.VersionNumber);
        Assert.Equal(new DateOnly(2027, 1, 15), movement.EffectiveDate);
        Assert.Equal(420.00m, movement.Amount);
        Assert.Equal("Ana Garcia", movement.RecordedBy);
        Assert.Equal(@case.Now, movement.RecordedAt);
        Assert.Equal("Issued from quote Q-000001", movement.Reason);
    }

    [Fact]
    [Trait("Spec", "003:FR-003")]
    [Trait("Spec", "003:FR-010")]
    [Trait("Spec", "003:FR-018")]
    [Trait("Spec", "003:EC-012")]
    public void Refusals_carry_the_catalogue_messages_with_their_values_and_fields()
    {
        var expired = PolicyEntity.Issue(IssueCases.Get("IC-13").Quote, "", IssueCases.Get("IC-13").Now, IssueCases.Calendar);
        var startPassed = PolicyEntity.Issue(IssueCases.Get("IC-05").Quote, "Ana", IssueCases.Get("IC-05").Now, IssueCases.Calendar);
        var tooLong = PolicyEntity.Issue(IssueCases.Get("IC-11").Quote, IssueCases.Get("IC-11").AgentName, IssueCases.Get("IC-11").Now, IssueCases.Calendar);

        Assert.Equal(
            [
                new PolicyError("AGENT_NAME_REQUIRED", "agentName", "Enter your name."),
                new PolicyError("QUOTE_EXPIRED", "quoteReference", "Quote Q-000001 expired on 2027-01-04. Create a new quote."),
            ],
            expired.Errors);
        Assert.Equal(
            [new PolicyError("QUOTE_START_DATE_PASSED", "quoteReference", "The start date of quote Q-000001, 2026-12-19, has passed. Create a new quote.")],
            startPassed.Errors);
        Assert.Equal(
            [new PolicyError("AGENT_NAME_TOO_LONG", "agentName", "Your name must be 100 characters or fewer.")],
            tooLong.Errors);
    }

    [Fact]
    [Trait("Spec", "003:EC-001")]
    public void Issue_takes_today_from_the_instant_in_Madrid()
    {
        var quote = IssueCases.Get("IC-02").Quote;  // valid until 2027-01-04

        // 00:30 on 2027-01-05 in Madrid is 23:30 on 2027-01-04 in UTC: the business day is the 5th.
        var afterMidnight = new DateTimeOffset(2027, 1, 5, 0, 30, 0, TimeSpan.FromHours(1));

        Assert.Equal(
            ["QUOTE_EXPIRED"],
            PolicyEntity.Issue(quote, "Ana", afterMidnight, IssueCases.Calendar).Errors.Select(error => error.Code));
    }

    public static TheoryData<string> ReferenceCaseIds => new(ReferenceCaseRows().Keys);

    [Theory]
    [MemberData(nameof(ReferenceCaseIds))]
    [Trait("Spec", "003:FR-006")]
    [Trait("Spec", "003:SC-001")]
    public void A_policy_keeps_the_quotes_premium_and_breakdown_for_every_reference_case(string id)
    {
        var row = ReferenceCaseRows()[id];
        var breakdown = new PremiumBreakdown(row.BasePremium, row.LargeValueLoading, row.MinimumAdjustment, row.AnnualPremium);
        var quote = IssueCases.Get("IC-01").Quote with { InsuredValue = row.InsuredValue, Breakdown = breakdown };

        var policy = Assert.IsType<PolicyEntity>(
            PolicyEntity.Issue(quote, "Ana", IssueCases.Get("IC-01").Now, IssueCases.Calendar).Policy);

        Assert.Equal(breakdown, Assert.Single(policy.Versions).Breakdown);
        Assert.Equal(row.AnnualPremium, policy.PremiumInForce);
        Assert.Equal(row.AnnualPremium, Assert.Single(policy.Movements).Amount);
        Assert.Equal(
            row.AnnualPremium.ToString("0.00", CultureInfo.InvariantCulture),
            policy.PremiumInForce.ToString(CultureInfo.InvariantCulture));
    }

    private sealed record ReferenceRow(string Id, decimal InsuredValue, decimal BasePremium, decimal LargeValueLoading, decimal MinimumAdjustment, decimal AnnualPremium);

    private sealed record ReferenceDataset(IReadOnlyList<ReferenceRow> Cases);

    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    private static readonly Lazy<Dictionary<string, ReferenceRow>> _referenceRows = new(LoadReferenceRows);

    private static Dictionary<string, ReferenceRow> ReferenceCaseRows() => _referenceRows.Value;

    // tests/scenarios/rating-reference-cases.json: 001 RC-01..RC-11.
    private static Dictionary<string, ReferenceRow> LoadReferenceRows()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "scenarios", "rating-reference-cases.json");
        var dataset = JsonSerializer.Deserialize<ReferenceDataset>(File.ReadAllText(path), _json)
            ?? throw new InvalidOperationException("rating-reference-cases.json is empty.");
        return dataset.Cases.ToDictionary(c => c.Id, StringComparer.Ordinal);
    }
}
