using Northgate.BuildingBlocks.Rating;
using Northgate.Policy.Contracts;
using Northgate.Policy.Domain;
using PolicyEntity = Northgate.Policy.Domain.Policy;

namespace Northgate.Policy.Tests.Domain;

/// <summary>Policy.StatusOn (007 FR-005, EC-003): term 2027-01-15 to 2028-01-14, 420.00.</summary>
public sealed class PolicyStatusTests
{
    private static PolicyEntity Issued()
    {
        var quote = new IssuableQuote(
            "Q-000001", "Corner Books", BusinessType.RetailShop, 200_000.00m, new DateOnly(2027, 1, 15), new DateOnly(2028, 1, 14),
            PremiumCalculator.Calculate(BusinessType.RetailShop, 200_000.00m), new DateOnly(2027, 1, 14), QuoteReviewState.NotNeeded);
        return PolicyEntity.Issue(quote, "Ana Garcia", IssueCases.AtTenInMadrid(new DateOnly(2027, 1, 10)), IssueCases.Calendar).Policy!;
    }

    [Theory]
    [Trait("Spec", "007:FR-005")]
    [Trait("Spec", "007:EC-003")]
    [InlineData(2027, 1, 10, PolicyStatus.Active, 420.00)]
    [InlineData(2028, 1, 14, PolicyStatus.Active, 420.00)]
    [InlineData(2028, 1, 15, PolicyStatus.Expired, 0.00)]
    public void An_uncancelled_policy_is_active_through_its_term_end_date_and_expired_after(
        int year, int month, int day, PolicyStatus status, double premium)
    {
        var policy = Issued();
        var today = new DateOnly(year, month, day);

        Assert.Equal(status, policy.StatusOn(today));
        Assert.Equal((decimal)premium, policy.PremiumInForceOn(today));
    }

    [Fact]
    [Trait("Spec", "007:FR-005")]
    public void A_cancelled_policy_stays_cancelled_after_its_term()
    {
        var policy = Issued();
        Assert.Null(policy.Cancel(new DateOnly(2027, 7, 15), "Ben Ruiz", "Business closed", IssueCases.AtTenInMadrid(new DateOnly(2027, 7, 15)), IssueCases.Calendar));

        Assert.Equal(PolicyStatus.Cancelled, policy.StatusOn(new DateOnly(2028, 6, 1)));
        Assert.Equal(0.00m, policy.PremiumInForceOn(new DateOnly(2028, 6, 1)));
    }
}
