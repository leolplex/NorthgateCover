namespace Northgate.Policy.Contracts;

/// <summary>A policy's status, derived from its history. R04 adds Cancelled, R06 Expired.</summary>
public enum PolicyStatus
{
    Active,
}

/// <summary>What a premium movement records. R04 adds Cancellation.</summary>
public enum PremiumMovementType
{
    Issue,
    Endorsement,
}
