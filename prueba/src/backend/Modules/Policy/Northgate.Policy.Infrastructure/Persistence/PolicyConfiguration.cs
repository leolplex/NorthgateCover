using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Northgate.BuildingBlocks.Money;
using Northgate.BuildingBlocks.Rating;
using Northgate.Policy.Contracts;
using Northgate.Policy.Domain;

namespace Northgate.Policy.Infrastructure.Persistence;

/// <summary>Maps Policy to the Policies table per 003 data-model.md.</summary>
public sealed class PolicyConfiguration : IEntityTypeConfiguration<Domain.Policy>
{
    public void Configure(EntityTypeBuilder<Domain.Policy> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("Policies");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedOnAdd();

        // Derived, never stored (FR-007, research P-06).
        builder.Ignore(p => p.Number);
        builder.Ignore(p => p.Status);
        builder.Ignore(p => p.LatestVersion);
        builder.Ignore(p => p.InsuredValue);
        builder.Ignore(p => p.PremiumInForce);

        builder.Property(p => p.QuoteReference).IsRequired();
        builder.HasIndex(p => p.QuoteReference).IsUnique();
        // Copied from the quote, so Quoting's limit (200) applies.
        builder.Property(p => p.BusinessName).IsRequired().HasMaxLength(200);
        builder.Property(p => p.BusinessType).IsRequired().HasConversion(Converters.BusinessTypeCode);
        builder.Property(p => p.StartDate).IsRequired();
        builder.Property(p => p.TermEndDate).IsRequired();
        builder.Property(p => p.IssuedAt).IsRequired().HasConversion(Converters.Utc);
        builder.Property(p => p.IssuedOn).IsRequired();

        // Restrict: nothing in the model may delete history, whatever the triggers do.
        builder.HasMany(p => p.Versions).WithOne().HasForeignKey("PolicyId").IsRequired().OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(p => p.Versions).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(p => p.Movements).WithOne().HasForeignKey("PolicyId").IsRequired().OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(p => p.Movements).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>Maps PolicyVersion to the PolicyVersions table.</summary>
public sealed class PolicyVersionConfiguration : IEntityTypeConfiguration<PolicyVersion>
{
    public void Configure(EntityTypeBuilder<PolicyVersion> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("PolicyVersions");
        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).ValueGeneratedOnAdd();
        builder.Ignore(v => v.Breakdown);
        builder.HasIndex("PolicyId", nameof(PolicyVersion.Number)).IsUnique();

        builder.Property(v => v.EffectiveDate).IsRequired();
        builder.Property(v => v.InsuredValue).HasConversion(Converters.MoneyCents);
        builder.Property(v => v.BasePremium).HasConversion(Converters.MoneyCents);
        builder.Property(v => v.LargeValueLoading).HasConversion(Converters.MoneyCents);
        builder.Property(v => v.MinimumAdjustment).HasConversion(Converters.MoneyCents);
        builder.Property(v => v.AnnualPremium).HasConversion(Converters.MoneyCents);
    }
}

/// <summary>Maps PremiumMovement to the PremiumMovements table.</summary>
public sealed class PremiumMovementConfiguration : IEntityTypeConfiguration<PremiumMovement>
{
    public void Configure(EntityTypeBuilder<PremiumMovement> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("PremiumMovements");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedOnAdd();

        builder.Property(m => m.VersionNumber).IsRequired();
        builder.Property(m => m.Type).IsRequired().HasConversion(Converters.MovementTypeCode);
        builder.Property(m => m.EffectiveDate).IsRequired();
        builder.Property(m => m.Amount).HasConversion(Converters.MoneyCents);
        builder.Property(m => m.RecordedBy).IsRequired().HasMaxLength(IssueRules.AgentNameMaxLength);
        builder.Property(m => m.RecordedAt).IsRequired().HasConversion(Converters.Utc);
        builder.Property(m => m.Reason).IsRequired();

        // The plain index for reading a policy's movements, kept beside the filtered one.
        builder.HasIndex(["PolicyId"], "IX_PremiumMovements_PolicyId");

        // A policy is cancelled at most once, also under concurrency (005 research R-03).
        builder.HasIndex(["PolicyId"], "IX_PremiumMovements_PolicyId_Cancellation")
            .IsUnique()
            .HasFilter("\"Type\" = 'CANCELLATION'");
    }
}

/// <summary>
/// Storage conversions that delegate to the building blocks, so the rules are not duplicated
/// (research P-05): money as INTEGER cents read back with 2 decimals, business types and
/// movement types as their codes, instants in UTC so their text sorts in time order.
/// </summary>
internal static class Converters
{
    public static readonly ValueConverter<DateTimeOffset, DateTimeOffset> Utc = new(
        instant => instant.ToUniversalTime(),
        instant => instant);

    public static readonly ValueConverter<decimal, long> MoneyCents = new(
        amount => Money.ToCents(amount),
        cents => Money.FromCents(cents));

    public static readonly ValueConverter<BusinessType, string> BusinessTypeCode = new(
        type => RateTable.For(type).Code,
        code => BusinessTypeOf(code));

    public static readonly ValueConverter<PremiumMovementType, string> MovementTypeCode = new(
        type => CodeOf(type),
        code => MovementTypeOf(code));

    private static BusinessType BusinessTypeOf(string code) =>
        RateTable.TryFindByCode(code, out var entry)
            ? entry.Type
            : throw new InvalidOperationException($"Unknown business type code in the database: {code}");

    private static string CodeOf(PremiumMovementType type) => type switch
    {
        PremiumMovementType.Issue => "ISSUE",
        PremiumMovementType.Endorsement => "ENDORSEMENT",
        PremiumMovementType.Cancellation => "CANCELLATION",
        _ => throw new InvalidOperationException($"No code for premium movement type {type}."),
    };

    private static PremiumMovementType MovementTypeOf(string code) => code switch
    {
        "ISSUE" => PremiumMovementType.Issue,
        "ENDORSEMENT" => PremiumMovementType.Endorsement,
        "CANCELLATION" => PremiumMovementType.Cancellation,
        _ => throw new InvalidOperationException($"Unknown premium movement type code in the database: {code}"),
    };
}
