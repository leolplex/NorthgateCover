using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Northgate.Quoting.Contracts;
using Northgate.Quoting.Domain;

namespace Northgate.Quoting.Infrastructure.Persistence;

/// <summary>
/// Maps QuoteReview to the QuoteReviews table (008 plan): one row per quote at most, kept by a
/// unique index on QuoteId, so a concurrent second review fails (EC-001).
/// </summary>
public sealed class QuoteReviewConfiguration : IEntityTypeConfiguration<QuoteReview>
{
    public void Configure(EntityTypeBuilder<QuoteReview> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("QuoteReviews");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedOnAdd();

        builder.HasOne<Quote>().WithOne(q => q.Review).HasForeignKey<QuoteReview>(r => r.QuoteId);
        builder.HasIndex(r => r.QuoteId).IsUnique();

        builder.Property(r => r.Decision).IsRequired().HasConversion(decision => ToCode(decision), code => FromCode(code));
        builder.Property(r => r.ReviewerName).IsRequired().HasMaxLength(QuoteReview.ReviewerNameMaxLength);
        builder.Property(r => r.Reason).HasMaxLength(QuoteReview.ReasonMaxLength);
        builder.Property(r => r.ReviewedAt).IsRequired();
        builder.Property(r => r.ReviewedOn).IsRequired();
    }

    private static string ToCode(ReviewDecision decision) => decision switch
    {
        ReviewDecision.Approved => "APPROVED",
        ReviewDecision.Declined => "DECLINED",
        _ => throw new ArgumentOutOfRangeException(nameof(decision), decision, "Unknown review decision."),
    };

    private static ReviewDecision FromCode(string code) => code switch
    {
        "APPROVED" => ReviewDecision.Approved,
        "DECLINED" => ReviewDecision.Declined,
        _ => throw new InvalidOperationException($"Unknown review decision in the database: {code}"),
    };
}
