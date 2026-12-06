using Microsoft.EntityFrameworkCore;
using Northgate.BuildingBlocks.Rating;
using Northgate.Policy.Application;
using Northgate.Policy.Contracts;
using Northgate.Policy.Infrastructure.Persistence;
using Northgate.Policy.Tests.Domain;
using PolicyEntity = Northgate.Policy.Domain.Policy;

namespace Northgate.Policy.Tests.Persistence;

/// <summary>
/// A policy, its version 1 and its issue movement are saved together, or not at all, and read
/// back with every value and exact cents; a second policy for the same quote is refused by the
/// database (003 research P-04, P-05).
/// </summary>
public sealed class PolicyStoreTests : IDisposable
{
    private readonly PolicyDatabase _database = PolicyDatabase.Migrated();

    public void Dispose() => _database.Dispose();

    // 001 RC-06: Workshop, 500,000.01 → 2,250.00 + 225.00 = 2,475.00 (a value with odd cents).
    private static PolicyEntity Issued(string reference = "Q-000001")
    {
        var @case = IssueCases.Get("IC-01");
        var quote = @case.Quote with
        {
            Reference = reference,
            BusinessType = BusinessType.Workshop,
            InsuredValue = 500_000.01m,
            Breakdown = new PremiumBreakdown(2_250.00m, 225.00m, 0.00m, 2_475.00m),
        };
        return Assert.IsType<PolicyEntity>(PolicyEntity.Issue(quote, "  Ana Garcia ", @case.Now, IssueCases.Calendar).Policy);
    }

    private async Task Save(PolicyEntity policy)
    {
        await using var context = _database.NewContext();
        await new PolicyStore(context).AddAsync(policy, TestContext.Current.CancellationToken);
    }

    [Fact]
    [Trait("Spec", "003:FR-006")]
    [Trait("Spec", "003:FR-007")]
    [Trait("Spec", "003:FR-008")]
    [Trait("Spec", "003:FR-009")]
    [Trait("Spec", "003:FR-013")]
    [Trait("Spec", "003:SC-001")]
    [Trait("Spec", "003:SC-003")]
    public async Task A_policy_its_version_and_its_movement_round_trip_with_every_value()
    {
        var issued = Issued();
        await Save(issued);

        await using var context = _database.NewContext();
        var found = await new PolicyStore(context).FindByQuoteReferenceAsync("Q-000001", TestContext.Current.CancellationToken);

        var policy = Assert.IsType<PolicyEntity>(found);
        Assert.Equal("P-000001", policy.Number);
        Assert.Equal("Q-000001", policy.QuoteReference);
        Assert.Equal("Corner Books", policy.BusinessName);
        Assert.Equal(BusinessType.Workshop, policy.BusinessType);
        Assert.Equal(new DateOnly(2027, 1, 15), policy.StartDate);
        Assert.Equal(new DateOnly(2028, 1, 14), policy.TermEndDate);
        Assert.Equal(issued.IssuedAt, policy.IssuedAt);
        Assert.Equal(new DateOnly(2026, 12, 10), policy.IssuedOn);
        Assert.Equal(PolicyStatus.Active, policy.Status);

        var version = Assert.Single(policy.Versions);
        Assert.Equal(1, version.Number);
        Assert.Equal(new DateOnly(2027, 1, 15), version.EffectiveDate);
        Assert.Equal("500000.01", version.InsuredValue.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(new PremiumBreakdown(2_250.00m, 225.00m, 0.00m, 2_475.00m), version.Breakdown);
        Assert.Equal("2475.00", policy.PremiumInForce.ToString(System.Globalization.CultureInfo.InvariantCulture));

        var movement = Assert.Single(policy.Movements);
        Assert.Equal(PremiumMovementType.Issue, movement.Type);
        Assert.Equal(1, movement.VersionNumber);
        Assert.Equal(new DateOnly(2027, 1, 15), movement.EffectiveDate);
        Assert.Equal("2475.00", movement.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal("Ana Garcia", movement.RecordedBy);
        Assert.Equal(issued.IssuedAt, movement.RecordedAt);
        Assert.Equal("Issued from quote Q-000001", movement.Reason);

        // Stored as data-model.md says: cents, codes, ISO dates.
        Assert.Equal(
            "1|50000001|225000|22500|0|247500",
            _database.Rows("SELECT PolicyId, InsuredValue, BasePremium, LargeValueLoading, MinimumAdjustment, AnnualPremium FROM PolicyVersions"));
        Assert.Equal(
            "WORKSHOP|2027-01-15|2028-01-14|2026-12-10",
            _database.Rows("SELECT BusinessType, StartDate, TermEndDate, IssuedOn FROM Policies"));
        Assert.Equal(
            "1|1|ISSUE|2027-01-15|247500|Ana Garcia",
            _database.Rows("SELECT PolicyId, VersionNumber, Type, EffectiveDate, Amount, RecordedBy FROM PremiumMovements"));

        // Instants are stored in UTC (data-model.md), whatever offset they were issued with.
        Assert.Equal("2026-12-10 09:00:00+00:00", _database.Rows("SELECT IssuedAt FROM Policies"));
        Assert.Equal("2026-12-10 09:00:00+00:00", _database.Rows("SELECT RecordedAt FROM PremiumMovements"));
    }

    [Fact]
    [Trait("Spec", "003:FR-015")]
    public async Task No_policy_is_found_for_a_quote_never_issued()
    {
        await Save(Issued());

        await using var context = _database.NewContext();
        Assert.Null(await new PolicyStore(context).FindByQuoteReferenceAsync("Q-000002", TestContext.Current.CancellationToken));
    }

    [Fact]
    [Trait("Spec", "003:FR-004")]
    [Trait("Spec", "003:FR-007")]
    public async Task The_policy_number_for_a_quote_is_found_and_none_for_a_quote_never_issued()
    {
        await Save(Issued());
        await Save(Issued("Q-000002"));

        await using var context = _database.NewContext();
        var store = new PolicyStore(context);
        Assert.Equal("P-000002", await store.FindPolicyNumberAsync("Q-000002", TestContext.Current.CancellationToken));
        Assert.Null(await store.FindPolicyNumberAsync("Q-000003", TestContext.Current.CancellationToken));
    }

    [Fact]
    [Trait("Spec", "003:FR-013")]
    [Trait("Spec", "003:EC-009")]
    public async Task A_failure_while_saving_leaves_no_policy_and_no_version()
    {
        // The movement is the last insert of the three: make it fail.
        _database.Execute("CREATE TRIGGER Test_FailMovement BEFORE INSERT ON PremiumMovements BEGIN SELECT RAISE(ABORT, 'simulated failure'); END;");

        await Assert.ThrowsAsync<DbUpdateException>(() => Save(Issued()));

        Assert.Equal(0, _database.Count("Policies"));
        Assert.Equal(0, _database.Count("PolicyVersions"));
        Assert.Equal(0, _database.Count("PremiumMovements"));
    }

    [Fact]
    [Trait("Spec", "003:FR-004")]
    [Trait("Spec", "003:EC-003")]
    public async Task A_second_policy_for_the_same_quote_is_refused_as_a_duplicate_and_nothing_is_added()
    {
        await Save(Issued());

        await Assert.ThrowsAsync<DuplicateQuoteException>(() => Save(Issued()));

        Assert.Equal(1, _database.Count("Policies"));
        Assert.Equal(1, _database.Count("PolicyVersions"));
        Assert.Equal(1, _database.Count("PremiumMovements"));
    }

    [Fact]
    [Trait("Spec", "003:FR-004")]
    public async Task After_a_refused_duplicate_the_store_tracks_nothing_so_a_later_save_does_not_retry_it()
    {
        await Save(Issued());
        await using var context = _database.NewContext();
        var store = new PolicyStore(context);

        await Assert.ThrowsAsync<DuplicateQuoteException>(() => store.AddAsync(Issued(), TestContext.Current.CancellationToken));

        Assert.Empty(context.ChangeTracker.Entries());
        await store.AddAsync(Issued("Q-000002"), TestContext.Current.CancellationToken);
        Assert.Equal(2, _database.Count("Policies"));
    }

    [Fact]
    [Trait("Spec", "003:FR-007")]
    public async Task Policies_for_different_quotes_are_numbered_in_order()
    {
        await Save(Issued("Q-000001"));
        await Save(Issued("Q-000002"));

        await using var context = _database.NewContext();
        var second = await new PolicyStore(context).FindByQuoteReferenceAsync("Q-000002", TestContext.Current.CancellationToken);
        Assert.Equal("P-000002", second?.Number);
    }
}
