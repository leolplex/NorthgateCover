namespace Northgate.Policy.Contracts;

/// <summary>A policy's status, derived from its history. R06 adds Expired.</summary>
public enum PolicyStatus
{
    Active,
    Cancelled,
}

/// <summary>What a premium movement records.</summary>
public enum PremiumMovementType
{
    Issue,
    Endorsement,
    Cancellation,
}
