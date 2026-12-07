using Northgate.BuildingBlocks.Rating;
using Northgate.Policy.Contracts;
using Northgate.Policy.Domain;
using PolicyEntity = Northgate.Policy.Domain.Policy;

namespace Northgate.Policy.Tests.Domain;

/// <summary>
/// Policy.Endorse: the new version, the prorated ENDORSEMENT movement and the rules, on the
/// spec's policy: Retail shop, 200,000.00, term 2027-01-15 to 2028-01-14, 420.00.
/// </summary>
public sealed class PolicyEndorseTests
{
    private static readonly DateOnly _start = new(2027, 1, 15);
    private static readonly DateOnly _july15 = new(2027, 7, 15);

    private static PolicyEntity Issued()
    {
        var quote = new IssuableQuote(
            "Q-000001", "Corner Books", BusinessType.RetailShop, 200_000.00m, _start, new DateOnly(2028, 1, 14),
            PremiumCalculator.Calculate(BusinessType.RetailShop, 200_000.00m), new DateOnly(2027, 1, 14), QuoteReviewState.NotNeeded);
        var decision = PolicyEntity.Issue(quote, "Ana Garcia", IssueCases.AtTenInMadrid(new DateOnly(2027, 1, 10)), IssueCases.Calendar);
        return decision.Policy!;
    }

    private static PolicyError? Endorse(PolicyEntity policy, decimal value, DateOnly effective, DateOnly? today = null) =>
        policy.Endorse(value, effective, "Ben Ruiz", IssueCases.AtTenInMadrid(today ?? _july15), IssueCases.Calendar);

    [Theory]
    [Trait("Spec", "004:US1-AS1")]
    [Trait("Spec", "004:US1-AS2")]
    [Trait("Spec", "004:US1-AS3")]
    [Trait("Spec", "004:FR-003")]
    [Trait("Spec", "004:FR-004")]
    [Trait("Spec", "004:SC-001")]
    [InlineData(300_000.00, 2027, 7, 15, 630.00, 105.86)]
    [InlineData(100_000.00, 2027, 7, 15, 210.00, -105.86)]
    [InlineData(300_000.00, 2028, 1, 14, 630.00, 0.58)]
    public void An_endorsement_adds_version_2_and_the_prorated_movement(
        double value, int year, int month, int day, double annual, double amount)
    {
        var policy = Issued();
        var effective = new DateOnly(year, month, day);

        Assert.Null(Endorse(policy, (decimal)value, effective));

        var version = policy.LatestVersion;
        Assert.Equal(2, version.Number);
        Assert.Equal(effective, version.EffectiveDate);
        Assert.Equal((decimal)value, version.InsuredValue);
        Assert.Equal((decimal)annual, policy.PremiumInForce);
        var movement = policy.Movements[^1];
        Assert.Equal(PremiumMovementType.Endorsement, movement.Type);
        Assert.Equal(2, movement.VersionNumber);
        Assert.Equal(effective, movement.EffectiveDate);
        Assert.Equal((decimal)amount, movement.Amount);
    }

    [Fact]
    [Trait("Spec", "004:US1-AS4")]
    [Trait("Spec", "004:FR-005")]
    public void The_movement_records_who_when_and_why_and_version_1_stays()
    {
        var policy = Issued();
        var now = IssueCases.AtTenInMadrid(_july15);

        Assert.Null(policy.Endorse(300_000.00m, _july15, "Ben Ruiz", now, IssueCases.Calendar));

        var movement = policy.Movements[^1];
        Assert.Equal("Ben Ruiz", movement.RecordedBy);
        Assert.Equal(now, movement.RecordedAt);
        Assert.Equal("Insured value changed from 200,000.00 to 300,000.00", movement.Reason);
        Assert.Equal(200_000.00m, policy.Versions[0].InsuredValue);
        Assert.Equal(420.00m, policy.Movements[0].Amount);
    }

    [Fact]
    [Trait("Spec", "004:EC-002")]
    public void A_second_endorsement_prorates_from_the_premium_in_force()
    {
        var policy = Issued();
        Assert.Null(Endorse(policy, 300_000.00m, _july15));

        Assert.Null(Endorse(policy, 400_000.00m, _july15));

        Assert.Equal(3, policy.LatestVersion.Number);
        Assert.Equal(840.00m, policy.PremiumInForce);
        Assert.Equal(105.86m, policy.Movements[^1].Amount);
    }

    [Fact]
    [Trait("Spec", "004:EC-003")]
    public void The_minimum_premium_and_the_large_value_loading_apply()
    {
        var policy = Issued();
        Assert.Null(Endorse(policy, 50_000.00m, _july15));
        Assert.Equal(150.00m, policy.PremiumInForce);

        Assert.Null(Endorse(policy, 600_000.00m, _july15));
        Assert.Equal(1_386.00m, policy.PremiumInForce);
    }

    [Theory]
    [Trait("Spec", "004:US2-AS2")]
    [Trait("Spec", "004:FR-002")]
    [Trait("Spec", "004:EC-001")]
    [InlineData(2027, 7, 14, "The effective date must be between 2027-07-15 and 2028-01-14.")]
    [InlineData(2028, 1, 15, "The effective date must be between 2027-07-15 and 2028-01-14.")]
    public void A_date_before_today_or_after_the_term_is_refused(int year, int month, int day, string message)
    {
        var policy = Issued();

        var error = Endorse(policy, 300_000.00m, new DateOnly(year, month, day));

        Assert.Equal(new PolicyError(PolicyErrorCode.EndorsementDateOutOfTerm, "effectiveDate", message), error);
        Assert.Single(policy.Versions);
    }

    [Fact]
    [Trait("Spec", "004:FR-002")]
    public void Before_the_term_starts_the_earliest_date_is_the_start_date()
    {
        var policy = Issued();

        var error = Endorse(policy, 300_000.00m, new DateOnly(2027, 1, 12), today: new DateOnly(2027, 1, 11));

        Assert.Equal("The effective date must be between 2027-01-15 and 2028-01-14.", error?.Message);
    }

    [Fact]
    [Trait("Spec", "004:US2-AS3")]
    public void A_date_before_the_current_version_is_refused()
    {
        var policy = Issued();
        Assert.Null(Endorse(policy, 300_000.00m, new DateOnly(2027, 9, 1)));

        var error = Endorse(policy, 400_000.00m, new DateOnly(2027, 8, 1));

        Assert.Equal(PolicyErrorCode.EndorsementDateBeforeCurrentVersion, error?.Code);
        Assert.Equal("The effective date cannot be before 2027-09-01, when the current version starts.", error?.Message);
        Assert.Equal(2, policy.Versions.Count);
    }

    [Fact]
    [Trait("Spec", "004:US2-AS5")]
    [Trait("Spec", "004:EC-004")]
    public void The_same_insured_value_is_refused_and_nothing_is_added()
    {
        var policy = Issued();

        var error = Endorse(policy, 200_000.00m, _july15);

        Assert.Equal(new PolicyError(PolicyErrorCode.EndorsementNoChange, "insuredValue", "The insured value is already 200,000.00."), error);
        Assert.Single(policy.Versions);
        Assert.Single(policy.Movements);
    }

    [Fact]
    [Trait("Spec", "004:FR-004")]
    public void A_leap_year_term_divides_by_366_days()
    {
        // 2027-03-01 to 2028-02-29 holds 29 February: 210.00 x 1 / 366 = 0.57 (not 0.58).
        Assert.Equal(0.57m, EndorseRules.ProratedAmount(
            420.00m, 630.00m, new DateOnly(2028, 2, 29), new DateOnly(2027, 3, 1), new DateOnly(2028, 2, 29)));
    }
}
