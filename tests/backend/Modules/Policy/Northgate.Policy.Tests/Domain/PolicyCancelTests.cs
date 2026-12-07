using Northgate.BuildingBlocks.Rating;
using Northgate.Policy.Contracts;
using Northgate.Policy.Domain;
using PolicyEntity = Northgate.Policy.Domain.Policy;

namespace Northgate.Policy.Tests.Domain;

/// <summary>
/// Policy.Cancel (005) on Retail shop, 200,000.00, term 2027-01-15 to 2028-01-14, 420.00,
/// today 2027-07-15 Europe/Madrid.
/// </summary>
public sealed class PolicyCancelTests
{
    private static readonly DateOnly _july15 = new(2027, 7, 15);

    private static PolicyEntity Issued()
    {
        var quote = new IssuableQuote(
            "Q-000001", "Corner Books", BusinessType.RetailShop, 200_000.00m, new DateOnly(2027, 1, 15), new DateOnly(2028, 1, 14),
            PremiumCalculator.Calculate(BusinessType.RetailShop, 200_000.00m), new DateOnly(2027, 1, 14), QuoteReviewState.NotNeeded);
        return PolicyEntity.Issue(quote, "Ana Garcia", IssueCases.AtTenInMadrid(new DateOnly(2027, 1, 10)), IssueCases.Calendar).Policy!;
    }

    private static PolicyError? Cancel(PolicyEntity policy, DateOnly effective) =>
        policy.Cancel(effective, "Ben Ruiz", IssueCases.AtTenInMadrid(_july15), IssueCases.Calendar);

    [Theory]
    [Trait("Spec", "005:US1-AS1")]
    [Trait("Spec", "005:US1-AS2")]
    [Trait("Spec", "005:FR-003")]
    [Trait("Spec", "005:FR-004")]
    [Trait("Spec", "005:SC-001")]
    [InlineData(2027, 7, 15, -211.73)]
    [InlineData(2028, 1, 14, -1.15)]
    public void Cancelling_refunds_the_days_remaining_and_the_policy_is_cancelled(int year, int month, int day, double refund)
    {
        var policy = Issued();

        Assert.Null(Cancel(policy, new DateOnly(year, month, day)));

        Assert.Equal(PolicyStatus.Cancelled, policy.Status);
        Assert.Equal(0.00m, policy.PremiumInForce);
        Assert.Single(policy.Versions);
        var movement = policy.Movements[^1];
        Assert.Equal(PremiumMovementType.Cancellation, movement.Type);
        Assert.Equal((decimal)refund, movement.Amount);
        Assert.Equal(1, movement.VersionNumber);
    }

    [Fact]
    [Trait("Spec", "005:US1-AS3")]
    public void After_an_endorsement_the_refund_uses_the_new_premium()
    {
        var policy = Issued();
        Assert.Null(policy.Endorse(300_000.00m, _july15, "Ben Ruiz", IssueCases.AtTenInMadrid(_july15), IssueCases.Calendar));

        Assert.Null(Cancel(policy, new DateOnly(2027, 10, 1)));

        Assert.Equal(-182.96m, policy.Movements[^1].Amount);
        Assert.Equal(2, policy.Movements[^1].VersionNumber);
    }

    [Fact]
    [Trait("Spec", "005:US1-AS4")]
    public void The_movement_records_who_when_and_why()
    {
        var policy = Issued();
        var now = IssueCases.AtTenInMadrid(_july15);

        Assert.Null(policy.Cancel(_july15, "Ben Ruiz", now, IssueCases.Calendar));

        var movement = policy.Movements[^1];
        Assert.Equal(("Ben Ruiz", now, "Policy cancelled"), (movement.RecordedBy, movement.RecordedAt, movement.Reason));
    }

    [Fact]
    [Trait("Spec", "005:US2-AS2")]
    [Trait("Spec", "005:US2-AS3")]
    [Trait("Spec", "005:FR-005")]
    [Trait("Spec", "005:EC-002")]
    public void A_cancelled_policy_cannot_be_cancelled_or_endorsed()
    {
        var policy = Issued();
        Assert.Null(Cancel(policy, _july15));

        Assert.Equal(PolicyErrorCode.PolicyNotActive, Cancel(policy, _july15)?.Code);
        Assert.Equal(PolicyErrorCode.PolicyNotActive,
            policy.Endorse(300_000.00m, _july15, "Ben Ruiz", IssueCases.AtTenInMadrid(_july15), IssueCases.Calendar)?.Code);
        Assert.Equal(2, policy.Movements.Count);
    }

    [Theory]
    [Trait("Spec", "005:US2-AS4")]
    [Trait("Spec", "005:FR-002")]
    [Trait("Spec", "005:EC-001")]
    [InlineData(2027, 7, 14)]
    [InlineData(2028, 1, 15)]
    public void A_date_out_of_the_term_is_refused(int year, int month, int day)
    {
        var policy = Issued();

        Assert.Equal(PolicyErrorCode.EndorsementDateOutOfTerm, Cancel(policy, new DateOnly(year, month, day))?.Code);
        Assert.Equal(PolicyStatus.Active, policy.Status);
    }
}
