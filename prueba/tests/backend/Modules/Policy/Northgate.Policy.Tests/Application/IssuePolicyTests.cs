using System.Globalization;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Northgate.BuildingBlocks.Rating;
using Northgate.Policy.Application;
using Northgate.Policy.Contracts;
using Northgate.Policy.Infrastructure;
using Northgate.Policy.Infrastructure.Persistence;
using Northgate.Quoting.Contracts;
using Northgate.Quoting.Infrastructure;
using PolicyEntity = Northgate.Policy.Domain.Policy;

namespace Northgate.Policy.Tests.Application;

/// <summary>
/// The issue use case behind IPolicyModule, with both modules registered as the host does and
/// one shared in-memory database (003 research P-07, P-12). Quote Q-000001 is created on
/// 2026-12-05 (valid until 2027-01-04, cover from 2027-01-15).
/// </summary>
public sealed partial class IssuePolicyTests : IAsyncDisposable
{
    private static readonly DateTimeOffset _created = new(2026, 12, 5, 10, 0, 0, TimeSpan.FromHours(1));

    private readonly SqliteConnection _keepAlive;
    private readonly ServiceProvider _provider;

    public IssuePolicyTests()
        : this(new FakeTimeProvider(_created))
    {
    }

    private IssuePolicyTests(TimeProvider clock, Action<IServiceCollection>? replace = null)
    {
        Clock = clock;
        var connectionString = $"Data Source=issue-policy-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        _keepAlive = new SqliteConnection(connectionString);
        _keepAlive.Open();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Northgate"] = connectionString })
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton(clock);
        services.AddQuotingModule(configuration);
        services.AddPolicyModule(configuration);
        replace?.Invoke(services);
        _provider = services.BuildServiceProvider();
        _provider.MigrateQuotingDatabase();
        _provider.MigratePolicyDatabase();
    }

    private TimeProvider Clock { get; }

    public async ValueTask DisposeAsync()
    {
        await _provider.DisposeAsync();
        await _keepAlive.DisposeAsync();
    }

    private void SetToday(int year, int month, int day) =>
        ((FakeTimeProvider)Clock).SetUtcNow(new DateTimeOffset(year, month, day, 10, 0, 0, TimeSpan.FromHours(1)));

    private async Task<T> With<T>(Func<IServiceProvider, Task<T>> action)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await action(scope.ServiceProvider);
    }

    private Task<CreatedQuote> CreateQuote(string businessType = "RETAIL_SHOP", decimal insuredValue = 200_000.00m, string startDate = "2027-01-15") =>
        With(async services =>
        {
            var result = await services.GetRequiredService<IQuotingModule>().CreateQuoteAsync(
                new CreateQuote("Corner Books", businessType, insuredValue, startDate),
                TestContext.Current.CancellationToken);
            return Assert.IsType<CreatedQuote>(result.Quote);
        });

    private Task<IssuePolicyResult> Issue(string? reference, string? agentName = "Ana Garcia") =>
        With(services => services.GetRequiredService<IPolicyModule>().IssuePolicyAsync(
            new IssuePolicy(reference, agentName), TestContext.Current.CancellationToken));

    private long PolicyRows()
    {
        using var command = _keepAlive.CreateCommand();
        command.CommandText = "SELECT (SELECT COUNT(*) FROM Policies) + (SELECT COUNT(*) FROM PremiumMovements)";
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    [Fact]
    [Trait("Spec", "003:FR-001")]
    [Trait("Spec", "003:FR-017")]
    [Trait("Spec", "003:EC-008")]
    [Trait("Spec", "003:US1-AS1")]
    [Trait("Spec", "003:US1-AS2")]
    public async Task A_valid_quote_is_issued_as_an_active_policy_with_its_values_and_the_quote_is_unchanged()
    {
        var quote = await CreateQuote();
        SetToday(2026, 12, 10);

        var result = await Issue(" q-000001 ", "  Ana Garcia ");

        var policy = Assert.IsType<IssuedPolicy>(result.Policy);
        Assert.Null(result.Failure);
        Assert.Empty(result.Errors);
        Assert.Equal(
            new IssuedPolicy(
                "P-000001", "Q-000001", "Corner Books", BusinessType.RetailShop, 200_000.00m,
                new DateOnly(2027, 1, 15), new DateOnly(2028, 1, 14), PolicyStatus.Active, 420.00m,
                new DateOnly(2026, 12, 10), policy.Versions, policy.Movements),
            policy);
        Assert.Equal("420.00", policy.PremiumInForce.ToString(CultureInfo.InvariantCulture));

        var version = Assert.Single(policy.Versions);
        Assert.Equal(new PolicyVersionView(1, new DateOnly(2027, 1, 15), 200_000.00m, quote.Breakdown), version);

        var movement = Assert.Single(policy.Movements);
        Assert.Equal(
            new PremiumMovementView(
                PremiumMovementType.Issue, new DateOnly(2027, 1, 15), 420.00m, "Ana Garcia",
                new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.FromHours(1)), new DateOnly(2026, 12, 10), "Issued from quote Q-000001"),
            movement);

        // FR-017: issuing never changes the quote.
        var after = await With(services => services.GetRequiredService<IQuotingModule>().FindQuoteAsync("Q-000001", TestContext.Current.CancellationToken));
        Assert.Equal(quote, after);
    }

    [Fact]
    [Trait("Spec", "003:US1-AS4")]
    public async Task A_quote_with_a_large_value_loading_keeps_its_breakdown()
    {
        // 001 RC-06: Workshop, 500,000.01 → 2,250.00 + 225.00 = 2,475.00.
        await CreateQuote("WORKSHOP", 500_000.01m);

        var policy = Assert.IsType<IssuedPolicy>((await Issue("Q-000001")).Policy);

        Assert.Equal(2_475.00m, policy.PremiumInForce);
        Assert.Equal(new PremiumBreakdown(2_250.00m, 225.00m, 0.00m, 2_475.00m), Assert.Single(policy.Versions).Breakdown);
        Assert.Equal(2_475.00m, Assert.Single(policy.Movements).Amount);
    }

    [Fact]
    [Trait("Spec", "003:EC-001")]
    [Trait("Spec", "003:US1-AS3")]
    public async Task A_quote_is_issued_on_its_last_day_of_validity()
    {
        await CreateQuote();
        SetToday(2027, 1, 4);

        Assert.NotNull((await Issue("Q-000001")).Policy);
    }

    [Fact]
    [Trait("Spec", "003:EC-002")]
    public async Task One_request_reads_the_clock_once_so_it_uses_one_business_day()
    {
        var clock = new MidnightCrossingClock();
        await using var tests = new IssuePolicyTests(clock);
        // Cover starts today, 2026-12-05: a second reading (2026-12-06) would refuse the quote
        // as QUOTE_START_DATE_PASSED.
        await tests.CreateQuote(startDate: "2026-12-05");
        clock.Arm();

        var policy = Assert.IsType<IssuedPolicy>((await tests.Issue("Q-000001")).Policy);

        Assert.Equal(new DateOnly(2026, 12, 5), policy.IssuedOn);
        Assert.Equal(new DateOnly(2026, 12, 5), policy.StartDate);
        Assert.Equal(new DateTimeOffset(2026, 12, 5, 23, 59, 59, 999, TimeSpan.FromHours(1)), Assert.Single(policy.Movements).RecordedAt);
    }

    [Fact]
    [Trait("Spec", "003:FR-005")]
    [Trait("Spec", "003:US2-AS3")]
    public async Task An_unknown_reference_is_refused_as_not_found_and_nothing_is_saved()
    {
        await CreateQuote();

        var result = await Issue("Q-999999");

        Assert.Equal(IssueFailure.QuoteNotFound, result.Failure);
        Assert.Equal([new PolicyError("QUOTE_NOT_FOUND", "quoteReference", "No quote has this reference.")], result.Errors);
        Assert.Null(result.Policy);
        Assert.Equal(0, PolicyRows());
    }

    [Fact]
    [Trait("Spec", "003:FR-004")]
    [Trait("Spec", "003:EC-003")]
    [Trait("Spec", "003:US2-AS2")]
    public async Task A_quote_issued_once_is_refused_the_second_time_naming_its_policy()
    {
        await CreateQuote();
        await Issue("Q-000001");

        var second = await Issue("q-000001", "Luis");

        Assert.Equal(IssueFailure.AlreadyIssued, second.Failure);
        Assert.Equal(
            [new PolicyError("QUOTE_ALREADY_ISSUED", "quoteReference", "Quote Q-000001 has already been issued as policy P-000001.")],
            second.Errors);
        Assert.Equal(2, PolicyRows());
    }

    [Fact]
    [Trait("Spec", "003:FR-004")]
    [Trait("Spec", "003:US2-AS4")]
    [Trait("Spec", "003:SC-002")]
    public async Task A_request_that_loses_the_race_is_refused_naming_the_winners_policy()
    {
        // The loser's "already issued" check runs before the winner saves, so only the
        // database's unique index stops it (research P-04).
        var race = new LostRace();
        await using var tests = new IssuePolicyTests(
            new FakeTimeProvider(_created),
            services => services.AddScoped<IPolicyStore>(provider =>
                new LostRaceStore(new PolicyStore(provider.GetRequiredService<PolicyDbContext>()), race)));
        await tests.CreateQuote();
        await tests.Issue("Q-000001");
        race.HideTheWinnerOnce = true;

        var loser = await tests.Issue("Q-000001", "Luis");

        Assert.False(race.HideTheWinnerOnce);
        Assert.Equal(IssueFailure.AlreadyIssued, loser.Failure);
        Assert.Null(loser.Policy);
        Assert.Equal(
            [new PolicyError("QUOTE_ALREADY_ISSUED", "quoteReference", "Quote Q-000001 has already been issued as policy P-000001.")],
            loser.Errors);
        Assert.Equal(2, tests.PolicyRows());
    }

    private sealed class LostRace
    {
        public bool HideTheWinnerOnce { get; set; }
    }

    /// <summary>The real store, except that one lookup misses the winner, as a racing request would.</summary>
    private sealed class LostRaceStore(IPolicyStore inner, LostRace race) : IPolicyStore
    {
        public Task AddAsync(PolicyEntity policy, CancellationToken cancellationToken) =>
            inner.AddAsync(policy, cancellationToken);

        public Task<PolicyEntity?> FindByQuoteReferenceAsync(string quoteReference, CancellationToken cancellationToken) =>
            inner.FindByQuoteReferenceAsync(quoteReference, cancellationToken);

        public Task<(IReadOnlyList<PolicyEntity> Items, int Total)> SearchAsync(
            int? id, string? businessName, PolicyStatus? status, DateOnly today, int skip, int take, CancellationToken cancellationToken) =>
            inner.SearchAsync(id, businessName, status, today, skip, take, cancellationToken);

        public Task<PolicyEntity?> FindAsync(int id, CancellationToken cancellationToken) =>
            inner.FindAsync(id, cancellationToken);

        public Task<PolicyEntity?> FindForChangeAsync(int id, CancellationToken cancellationToken) =>
            inner.FindForChangeAsync(id, cancellationToken);

        public Task SaveChangesAsync(PolicyEntity policy, CancellationToken cancellationToken) =>
            inner.SaveChangesAsync(policy, cancellationToken);

        public Task<string?> FindPolicyNumberAsync(string quoteReference, CancellationToken cancellationToken)
        {
            if (race.HideTheWinnerOnce)
            {
                race.HideTheWinnerOnce = false;
                return Task.FromResult<string?>(null);
            }
            return inner.FindPolicyNumberAsync(quoteReference, cancellationToken);
        }

        public Task<IReadOnlyDictionary<string, string>> FindPolicyNumbersAsync(
            IReadOnlyCollection<string> quoteReferences, CancellationToken cancellationToken) =>
            inner.FindPolicyNumbersAsync(quoteReferences, cancellationToken);
    }

    [Fact]
    [Trait("Spec", "003:FR-003")]
    [Trait("Spec", "003:US2-AS1")]
    public async Task An_expired_quote_is_not_issuable()
    {
        await CreateQuote();
        SetToday(2027, 1, 5);

        var result = await Issue("Q-000001");

        Assert.Equal(IssueFailure.NotIssuable, result.Failure);
        Assert.Equal(
            [new PolicyError("QUOTE_EXPIRED", "quoteReference", "Quote Q-000001 expired on 2027-01-04. Create a new quote.")],
            result.Errors);
        Assert.Equal(0, PolicyRows());
    }

    [Fact]
    [Trait("Spec", "003:FR-018")]
    [Trait("Spec", "003:US2-AS5")]
    public async Task A_quote_whose_start_date_has_passed_is_not_issuable()
    {
        await CreateQuote(startDate: "2026-12-05");
        SetToday(2026, 12, 20);

        var result = await Issue("Q-000001");

        Assert.Equal(IssueFailure.NotIssuable, result.Failure);
        Assert.Equal(["QUOTE_START_DATE_PASSED"], result.Errors.Select(error => error.Code));
        Assert.Equal(0, PolicyRows());
    }

    [Fact]
    [Trait("Spec", "003:EC-012")]
    [Trait("Spec", "003:FR-019")]
    public async Task An_issued_quote_that_has_since_expired_is_refused_as_already_issued()
    {
        await CreateQuote();
        SetToday(2026, 12, 10);
        await Issue("Q-000001");
        SetToday(2027, 1, 20);

        var result = await Issue("Q-000001");

        Assert.Equal(IssueFailure.AlreadyIssued, result.Failure);
        Assert.Equal(["QUOTE_ALREADY_ISSUED"], result.Errors.Select(error => error.Code));
    }

    [Fact]
    [Trait("Spec", "003:FR-001")]
    public void The_Policy_module_refuses_to_register_without_the_Quoting_module()
    {
        var error = Assert.Throws<InvalidOperationException>(
            () => new ServiceCollection().AddPolicyModule(new ConfigurationBuilder().Build()));

        Assert.Contains("AddQuotingModule", error.Message, StringComparison.Ordinal);
    }

    public static TheoryData<string?, string?, string[]> FieldErrors => new()
    {
        { "Q-000001", null, ["AGENT_NAME_REQUIRED"] },
        { "Q-000001", new string('A', 101), ["AGENT_NAME_TOO_LONG"] },
        { null, "Ana", ["QUOTE_REFERENCE_REQUIRED"] },
        { "   ", "Ana", ["QUOTE_REFERENCE_REQUIRED"] },
        { "", " ", ["QUOTE_REFERENCE_REQUIRED", "AGENT_NAME_REQUIRED"] },
        { "Q-999999", "", ["AGENT_NAME_REQUIRED", "QUOTE_NOT_FOUND"] },
    };

    [Theory]
    [MemberData(nameof(FieldErrors))]
    [Trait("Spec", "003:FR-001")]
    [Trait("Spec", "003:FR-010")]
    [Trait("Spec", "003:EC-012")]
    public async Task Field_errors_are_invalid_and_come_with_any_quote_error(string? reference, string? agentName, string[] codes)
    {
        await CreateQuote();

        var result = await Issue(reference, agentName);

        Assert.Equal(IssueFailure.Invalid, result.Failure);
        Assert.Equal(codes, result.Errors.Select(error => error.Code));
        Assert.Equal(0, PolicyRows());
    }

    [Fact]
    [Trait("Spec", "003:EC-012")]
    public async Task A_bad_name_on_an_already_issued_quote_reports_both()
    {
        await CreateQuote();
        await Issue("Q-000001");

        var result = await Issue("Q-000001", " ");

        Assert.Equal(IssueFailure.Invalid, result.Failure);
        Assert.Equal(["AGENT_NAME_REQUIRED", "QUOTE_ALREADY_ISSUED"], result.Errors.Select(error => error.Code));
    }

    [Fact]
    [Trait("Spec", "003:FR-010")]
    public async Task The_options_give_the_agent_name_limit()
    {
        var options = await With(services => Task.FromResult(services.GetRequiredService<IPolicyModule>().GetPolicyOptions()));

        Assert.Equal(new PolicyOptions(100), options);
    }
}
