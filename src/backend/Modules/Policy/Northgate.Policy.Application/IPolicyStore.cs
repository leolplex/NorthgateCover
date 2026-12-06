namespace Northgate.Policy.Application;

/// <summary>Saves and reads policies. Append-only: there is no update or delete.</summary>
public interface IPolicyStore
{
    /// <summary>Saves the policy, its versions and its movements in one transaction (003 FR-013).</summary>
    Task AddAsync(Domain.Policy policy, CancellationToken cancellationToken);

    /// <summary>The policy issued from the quote, with versions and movements, or null.</summary>
    Task<Domain.Policy?> FindByQuoteReferenceAsync(string quoteReference, CancellationToken cancellationToken);
}
