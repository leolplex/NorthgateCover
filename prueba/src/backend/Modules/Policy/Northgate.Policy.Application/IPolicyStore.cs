using Northgate.Policy.Contracts;

namespace Northgate.Policy.Application;

/// <summary>Saves and reads policies. Append-only: there is no update or delete.</summary>
public interface IPolicyStore
{
    /// <summary>
    /// Saves the policy, its versions and its movements in one transaction (003 FR-013).
    /// Throws <see cref="DuplicateQuoteException"/> when a policy already exists for the quote.
    /// </summary>
    Task AddAsync(Domain.Policy policy, CancellationToken cancellationToken);

    /// <summary>The policy with versions and movements, read-only (006); or null.</summary>
    Task<Domain.Policy?> FindAsync(int id, CancellationToken cancellationToken);

    /// <summary>
    /// One page of policies (007), newest first, with versions and movements, and the number of
    /// matches. <paramref name="id"/> matches one policy; otherwise <paramref name="businessName"/>,
    /// if any, matches names containing it, ignoring ASCII case. <paramref name="status"/>, if any,
    /// is the status on <paramref name="today"/>. Read-only.
    /// </summary>
    Task<(IReadOnlyList<Domain.Policy> Items, int Total)> SearchAsync(
        int? id, string? businessName, PolicyStatus? status, DateOnly today, int skip, int take, CancellationToken cancellationToken);

    /// <summary>The policy with versions and movements, tracked so an endorsement can append to it; or null.</summary>
    Task<Domain.Policy?> FindForChangeAsync(int id, CancellationToken cancellationToken);

    /// <summary>
    /// Saves what was appended to a policy found by <see cref="FindForChangeAsync"/>, all or
    /// nothing. Throws <see cref="ConcurrentChangeException"/> when another change took the
    /// same version number first.
    /// </summary>
    Task SaveChangesAsync(Domain.Policy policy, CancellationToken cancellationToken);

    /// <summary>
    /// The policy issued from the quote, with versions and movements, or null. No use case reads
    /// a whole policy back yet: today only the store tests do, proving the round trip. It is kept
    /// for R05 (reading a policy back), the first use case that needs it.
    /// </summary>
    Task<Domain.Policy?> FindByQuoteReferenceAsync(string quoteReference, CancellationToken cancellationToken);

    /// <summary>
    /// The number of the policy issued from the quote, or null. Reads only the key, for the
    /// "already issued" check.
    /// </summary>
    Task<string?> FindPolicyNumberAsync(string quoteReference, CancellationToken cancellationToken);

    /// <summary>
    /// The numbers of the policies issued from these quotes, by quote reference; a quote never
    /// issued has no entry. Reads only the keys, in one query (011:FR-009).
    /// </summary>
    Task<IReadOnlyDictionary<string, string>> FindPolicyNumbersAsync(
        IReadOnlyCollection<string> quoteReferences, CancellationToken cancellationToken);
}

/// <summary>
/// The database refused a second policy for one quote: another request issued it first
/// (003 research P-04).
/// </summary>
public sealed class DuplicateQuoteException : Exception
{
    public DuplicateQuoteException()
    {
    }

    public DuplicateQuoteException(string message)
        : base(message)
    {
    }

    public DuplicateQuoteException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>Another change of the policy was saved first (004 research R-02).</summary>
public sealed class ConcurrentChangeException : Exception
{
    public ConcurrentChangeException()
    {
    }

    public ConcurrentChangeException(string message)
        : base(message)
    {
    }

    public ConcurrentChangeException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
