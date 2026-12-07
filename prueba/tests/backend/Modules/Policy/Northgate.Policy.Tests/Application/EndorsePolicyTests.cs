using Microsoft.Extensions.DependencyInjection;
using Northgate.BuildingBlocks.Calendar;
using Northgate.Policy.Application;
using Northgate.Policy.Contracts;

namespace Northgate.Policy.Tests.Application;

/// <summary>
/// The endorse use case (004) through IPolicyModule, on P-000001 issued from Q-000001
/// (Retail shop, 200,000.00, term 2027-01-15 to 2028-01-14), endorsed on 2027-07-15.
/// </summary>
public sealed partial class IssuePolicyTests
{
    private async Task IssueP000001()
    {
        await CreateQuote();
        SetToday(2027, 1, 4);
        Assert.NotNull((await Issue("Q-000001")).Policy);
        SetToday(2027, 7, 15);
    }

    private Task<EndorsePolicyResult> Endorse(
        string? number = "P-000001", decimal? value = 300_000.00m, string? date = "2027-07-15", string? agentName = "Ben Ruiz") =>
        With(services => services.GetRequiredService<IPolicyModule>().EndorsePolicyAsync(
            new EndorsePolicy(number, value, date, agentName), TestContext.Current.CancellationToken));

    [Fact]
    [Trait("Spec", "004:FR-001")]
    [Trait("Spec", "004:FR-005")]
    [Trait("Spec", "004:US1-AS1")]
    [Trait("Spec", "004:US1-AS4")]
    public async Task Endorsing_saves_version_2_and_the_movement()
    {
        await IssueP000001();

        var policy = Assert.IsType<IssuedPolicy>((await Endorse(" p-000001 ")).Policy);

        Assert.Equal(630.00m, policy.PremiumInForce);
        Assert.Equal(300_000.00m, policy.InsuredValue);
        Assert.Equal(2, policy.Versions.Count);
        var movement = policy.Movements[^1];
        Assert.Equal(PremiumMovementType.Endorsement, movement.Type);
        Assert.Equal(105.86m, movement.Amount);
        Assert.Equal("Ben Ruiz", movement.RecordedBy);

        // Saved: read back from the store in a new scope.
        var stored = await With(services => services.GetRequiredService<IPolicyStore>()
            .FindByQuoteReferenceAsync("Q-000001", TestContext.Current.CancellationToken));
        Assert.Equal(2, stored!.Versions.Count);
        Assert.Equal(PremiumMovementType.Endorsement, stored.Movements[^1].Type);
    }

    [Fact]
    [Trait("Spec", "004:US2-AS4")]
    [Trait("Spec", "004:US2-AS7")]
    [Trait("Spec", "004:FR-002")]
    public async Task Every_field_error_is_reported_and_nothing_is_saved()
    {
        await IssueP000001();
        var before = PolicyRows();

        var result = await Endorse(value: 5_000.00m, date: "15/07/2027", agentName: " ");

        Assert.Equal(EndorseFailure.Invalid, result.Failure);
        Assert.Equal(["INSURED_VALUE_OUT_OF_RANGE", "EFFECTIVE_DATE_REQUIRED", "AGENT_NAME_REQUIRED"], result.Errors.Select(error => error.Code));
        Assert.Equal(before, PolicyRows());
    }

    [Theory]
    [Trait("Spec", "004:US2-AS1")]
    [InlineData("P-999999")]
    [InlineData("Q-000001")]
    [InlineData(null)]
    public async Task An_unknown_policy_is_not_found(string? number)
    {
        await IssueP000001();

        var result = await Endorse(number);

        Assert.Equal(EndorseFailure.PolicyNotFound, result.Failure);
        Assert.Equal(new PolicyError("POLICY_NOT_FOUND", null, "No policy has this number."), Assert.Single(result.Errors));
    }

    [Fact]
    [Trait("Spec", "004:US2-AS5")]
    [Trait("Spec", "004:EC-004")]
    public async Task A_rule_refusal_saves_nothing()
    {
        await IssueP000001();
        var before = PolicyRows();

        var result = await Endorse(value: 200_000.00m);

        Assert.Equal(EndorseFailure.NotEndorsable, result.Failure);
        Assert.Equal("ENDORSEMENT_NO_CHANGE", Assert.Single(result.Errors).Code);
        Assert.Equal(before, PolicyRows());
    }

    [Fact]
    [Trait("Spec", "004:EC-002")]
    public async Task A_second_endorsement_builds_on_the_first()
    {
        await IssueP000001();
        Assert.NotNull((await Endorse()).Policy);

        var policy = Assert.IsType<IssuedPolicy>((await Endorse(value: 400_000.00m)).Policy);

        Assert.Equal([1, 2, 3], policy.Versions.Select(version => version.Number));
        Assert.Equal(840.00m, policy.PremiumInForce);
    }

    [Fact]
    [Trait("Spec", "004:FR-005")]
    public async Task A_stale_change_loses_to_the_one_saved_first()
    {
        await IssueP000001();
        await using var first = _provider.CreateAsyncScope();
        await using var second = _provider.CreateAsyncScope();
        var calendar = _provider.GetRequiredService<BusinessCalendar>();
        var token = TestContext.Current.CancellationToken;
        var firstStore = first.ServiceProvider.GetRequiredService<IPolicyStore>();
        var secondStore = second.ServiceProvider.GetRequiredService<IPolicyStore>();
        var firstPolicy = (await firstStore.FindForChangeAsync(1, token))!;
        var secondPolicy = (await secondStore.FindForChangeAsync(1, token))!;
        Assert.Null(firstPolicy.Endorse(300_000.00m, new DateOnly(2027, 7, 15), "Ben Ruiz", calendar.Now, calendar));
        Assert.Null(secondPolicy.Endorse(400_000.00m, new DateOnly(2027, 7, 15), "Ana Garcia", calendar.Now, calendar));

        await firstStore.SaveChangesAsync(firstPolicy, token);

        await Assert.ThrowsAsync<ConcurrentChangeException>(() => secondStore.SaveChangesAsync(secondPolicy, token));
        var stored = await With(services => services.GetRequiredService<IPolicyStore>().FindByQuoteReferenceAsync("Q-000001", token));
        Assert.Equal(300_000.00m, stored!.InsuredValue);
    }
}
