using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Northgate.BuildingBlocks.Calendar;
using Northgate.Quoting.Application;
using Northgate.Quoting.Contracts;
using Northgate.Quoting.Domain;
using Northgate.Quoting.Infrastructure;
using Northgate.Quoting.Infrastructure.Persistence;

namespace Northgate.Quoting.Tests.Application;

/// <summary>
/// 008:EC-001: two reviews at the same time. The use case found no review, but another request
/// saved one before this one: the unique index refuses the second, the first is kept, and the
/// loser gets QUOTE_ALREADY_REVIEWED, not an error.
/// </summary>
public sealed class ReviewQuoteRaceTests : IAsyncDisposable
{
    private readonly SqliteConnection _keepAlive;
    private readonly ServiceProvider _provider;

    public ReviewQuoteRaceTests()
    {
        var connectionString = $"Data Source=review-race-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        _keepAlive = new SqliteConnection(connectionString);
        _keepAlive.Open();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Northgate"] = connectionString })
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.FromHours(1))));
        services.AddQuotingModule(configuration);
        services.RemoveAll<IQuoteStore>();
        services.AddScoped<IQuoteStore>(sp => new LostRaceStore(
            new QuoteStore(sp.GetRequiredService<QuotingDbContext>()),
            sp.GetRequiredService<IServiceScopeFactory>(),
            sp.GetRequiredService<BusinessCalendar>()));
        _provider = services.BuildServiceProvider();
        _provider.MigrateQuotingDatabase();
    }

    public async ValueTask DisposeAsync()
    {
        await _provider.DisposeAsync();
        await _keepAlive.DisposeAsync();
    }

    [Fact]
    [Trait("Spec", "008:EC-001")]
    public async Task EC001_the_first_review_is_kept_and_the_second_is_already_reviewed()
    {
        await using var scope = _provider.CreateAsyncScope();
        var quoting = scope.ServiceProvider.GetRequiredService<IQuotingModule>();
        var token = TestContext.Current.CancellationToken;
        var created = await quoting.CreateQuoteAsync(new CreateQuote("Big Office", "OFFICE", 1_200_000.00m, "2026-12-05"), token);
        Assert.NotNull(created.Quote);

        var result = await quoting.ReviewQuoteAsync(new ReviewQuote("Q-000001", "DECLINE", "Ben Ruiz", "Too large"), token);

        Assert.Equal(ReviewFailure.AlreadyReviewed, result.Failure);
        Assert.Equal([new QuoteError("QUOTE_ALREADY_REVIEWED", "quoteReference", "Quote Q-000001 has already been reviewed.")], result.Errors);
        var kept = await quoting.FindQuoteAsync("Q-000001", token);
        Assert.Equal(ReviewDecision.Approved, kept?.Review.Decision);
        Assert.Equal("Ana Garcia", kept?.Review.ReviewerName);
    }

    /// <summary>
    /// Just before the review it was asked to save, another request (its own scope and
    /// DbContext, as in production) saves an approval by Ana Garcia.
    /// </summary>
    private sealed class LostRaceStore(IQuoteStore inner, IServiceScopeFactory scopes, BusinessCalendar calendar) : IQuoteStore
    {
        public Task AddAsync(Quote quote, CancellationToken cancellationToken) => inner.AddAsync(quote, cancellationToken);

        public Task<Quote?> FindAsync(int id, CancellationToken cancellationToken) => inner.FindAsync(id, cancellationToken);

        public Task<(IReadOnlyList<Quote> Items, int Total)> SearchAsync(
            int? id, string? businessName, int skip, int take, CancellationToken cancellationToken) =>
            inner.SearchAsync(id, businessName, skip, take, cancellationToken);

        public async Task AddReviewAsync(QuoteReview review, CancellationToken cancellationToken)
        {
            await using (var other = scopes.CreateAsyncScope())
            {
                var store = new QuoteStore(other.ServiceProvider.GetRequiredService<QuotingDbContext>());
                var quote = await store.FindAsync(review.QuoteId, cancellationToken) ?? throw new InvalidOperationException("No quote.");
                var winner = QuoteReview.Create(quote, new ValidReview(ReviewDecision.Approved, "Ana Garcia", null), calendar, calendar.Now);
                await store.AddReviewAsync(winner, cancellationToken);
            }
            await inner.AddReviewAsync(review, cancellationToken);
        }
    }
}
