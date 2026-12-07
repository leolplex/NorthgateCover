using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Northgate.BuildingBlocks.Rating;
using Northgate.Quoting.Domain;

namespace Northgate.Quoting.Infrastructure.Persistence;

/// <summary>Maps Quote to the Quotes table per data-model.md.</summary>
public sealed class QuoteConfiguration : IEntityTypeConfiguration<Quote>
{
    private static readonly ValueConverter<BusinessType, string> _businessTypeCode = new(
        type => RateTable.For(type).Code,
        code => FromCode(code));

    public void Configure(EntityTypeBuilder<Quote> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("Quotes");
        builder.HasKey(q => q.Id);
        builder.Property(q => q.Id).ValueGeneratedOnAdd();

        // Derived, never stored (FR-008, research R-06).
        builder.Ignore(q => q.Reference);
        builder.Ignore(q => q.Breakdown);

        builder.Property(q => q.BusinessName).IsRequired().HasMaxLength(QuoteRequestValidator.BusinessNameMaxLength);
        builder.Property(q => q.BusinessType).IsRequired().HasConversion(_businessTypeCode);

        var money = new MoneyCentsConverter();
        builder.Property(q => q.InsuredValue).HasConversion(money);
        builder.Property(q => q.BasePremium).HasConversion(money);
        builder.Property(q => q.LargeValueLoading).HasConversion(money);
        builder.Property(q => q.MinimumAdjustment).HasConversion(money);
        builder.Property(q => q.AnnualPremium).HasConversion(money);

        // DateOnly is stored as yyyy-MM-dd text; CreatedAt as ISO-8601 text in UTC.
        builder.Property(q => q.StartDate).IsRequired();
        builder.Property(q => q.TermEndDate).IsRequired();
        builder.Property(q => q.CreatedAt).IsRequired();
        builder.Property(q => q.CreatedOn).IsRequired();
        builder.Property(q => q.ValidUntil).IsRequired();

        // Its own table, so Quotes stays R01's byte for byte (002:FR-006); saved with the quote.
        builder.OwnsOne(q => q.ReviewRequirement, requirement =>
        {
            requirement.ToTable("QuoteReviewRequirements");
            requirement.WithOwner().HasForeignKey("QuoteId");
            requirement.HasKey("QuoteId");
            requirement.Property(r => r.Threshold).HasConversion(money);
        });
        builder.Navigation(q => q.ReviewRequirement).IsRequired(false);
    }

    private static BusinessType FromCode(string code) =>
        RateTable.TryFindByCode(code, out var entry)
            ? entry.Type
            : throw new InvalidOperationException($"Unknown business type code in the database: {code}");
}
