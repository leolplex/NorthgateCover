using Northgate.Quoting.Domain;

namespace Northgate.Quoting.Application;

/// <summary>
/// The setting section Review, read when the application starts (008:FR-006): quotes whose
/// insured value is at or above <see cref="InsuredValueThreshold"/> need review.
/// </summary>
public sealed class ReviewOptions
{
    public decimal InsuredValueThreshold { get; set; } = Quote.DefaultReviewThreshold;

    /// <summary>A positive amount with at most 2 decimals.</summary>
    public bool IsValid() =>
        InsuredValueThreshold > 0 && decimal.Round(InsuredValueThreshold, 2) == InsuredValueThreshold;
}
