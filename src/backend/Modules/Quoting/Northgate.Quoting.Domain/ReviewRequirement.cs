namespace Northgate.Quoting.Domain;

/// <summary>
/// Why a quote needs review: its insured value was at or above this threshold when it was
/// created (008:FR-001). Saved with the quote and never changed.
/// </summary>
public sealed class ReviewRequirement
{
    // For the persistence layer only.
    private ReviewRequirement() { }

    internal ReviewRequirement(decimal threshold) => Threshold = threshold;

    public decimal Threshold { get; private set; }
}
