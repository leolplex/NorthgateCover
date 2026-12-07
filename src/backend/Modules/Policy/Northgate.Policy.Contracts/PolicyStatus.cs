namespace Northgate.Policy.Contracts;

/// <summary>A policy's status, derived from its history and today (007 FR-005).</summary>
public enum PolicyStatus
{
    Active,
    Cancelled,
    Expired,
}

/// <summary>What a premium movement records.</summary>
public enum PremiumMovementType
{
    Issue,
    Endorsement,
    Cancellation,
}
