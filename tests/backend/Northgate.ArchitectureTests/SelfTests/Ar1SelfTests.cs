using Northgate.ArchitectureTests.Rules;

namespace Northgate.ArchitectureTests.SelfTests;

/// <summary>AR-1 can fail: it reports exactly the fixtures written to break it (002 FR-009).</summary>
public sealed class Ar1SelfTests
{
    private const string Root = "Northgate.ArchitectureTests.Fixtures.Ar1";

    [Fact]
    [Trait("Spec", "002:FR-009")]
    [Trait("Spec", "002:US3-AS2")]
    public void Code_outside_a_module_calling_its_internals_is_reported_by_AR_1()
    {
        var violations = ArchitectureRules.All["AR-1 contract-only access"](ArchitectureScope.Fixtures(Root));

        Assert.Equal(
        [
            $"{Root}.Api.ApplicationCallingEndpoint -> {Root}.Quoting.Application.QuoteUseCase",
            $"{Root}.Api.DomainCallingEndpoint -> {Root}.Quoting.Domain.Quote",
            $"{Root}.Api.GenericOnlyEndpoint -> {Root}.Quoting.Domain.Quote",
            $"{Root}.Api.PersistenceCallingEndpoint -> {Root}.Quoting.Infrastructure.QuotingDbContext",
            $"{Root}.Policy.Application.IssuePolicy -> {Root}.Quoting.Domain.Quote",
        ],
            violations);
        Assert.StartsWith("AR-1 contract-only access:", ArchitectureRules.Report("AR-1 contract-only access", violations), StringComparison.Ordinal);
    }
}
