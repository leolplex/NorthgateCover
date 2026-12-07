using Northgate.Policy.Contracts;

namespace Northgate.Policy.Domain;

/// <summary>
/// One premium change, with who, when and why (003 FR-009, FR-010, FR-011). Append-only.
/// </summary>
public sealed class PremiumMovement
{
    // For the persistence layer only.
    private PremiumMovement()
    {
        RecordedBy = string.Empty;
        Reason = string.Empty;
    }

    internal PremiumMovement(
        PremiumMovementType type,
        int versionNumber,
        DateOnly effectiveDate,
        decimal amount,
        string recordedBy,
        DateTimeOffset recordedAt,
        string reason)
    {
        Type = type;
        VersionNumber = versionNumber;
        EffectiveDate = effectiveDate;
        Amount = amount;
        RecordedBy = recordedBy;
        RecordedAt = recordedAt;
        Reason = reason;
    }

    public int Id { get; private set; }
    public PremiumMovementType Type { get; private set; }
    public int VersionNumber { get; private set; }
    public DateOnly EffectiveDate { get; private set; }
    public decimal Amount { get; private set; }
    public string RecordedBy { get; private set; }
    public DateTimeOffset RecordedAt { get; private set; }
    public string Reason { get; private set; }
}
