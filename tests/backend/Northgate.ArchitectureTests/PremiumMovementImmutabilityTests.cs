using System.Reflection;
using Northgate.Policy.Application;
using Northgate.Policy.Domain;
using Northgate.Policy.Infrastructure.Persistence;

namespace Northgate.ArchitectureTests;

/// <summary>
/// 009:US3-AS2: the code offers no way to change or remove a saved premium movement. The
/// triggers refuse it in the store (TraceabilityTests); this shows nothing in the code tries.
/// </summary>
public sealed class PremiumMovementImmutabilityTests
{
    private static readonly string[] ChangingVerbs = ["Update", "Remove", "Delete"];

    [Fact]
    [Trait("Spec", "009:US3-AS2")]
    [Trait("Spec", "009:FR-003")]
    public void A_premium_movement_has_no_public_setter_or_method()
    {
        var type = typeof(PremiumMovement);

        var settable = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.SetMethod is { IsPublic: true })
            .Select(p => p.Name);
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName)
            .Select(m => m.Name);

        Assert.Empty(settable);
        Assert.Empty(methods);
    }

    [Theory]
    [Trait("Spec", "009:US3-AS2")]
    [Trait("Spec", "009:FR-003")]
    [InlineData(typeof(IPolicyStore))]
    [InlineData(typeof(PolicyStore))]
    [InlineData(typeof(Policy.Domain.Policy))]
    public void Nothing_offers_to_update_remove_or_delete(Type type)
    {
        var changing = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
            .Select(m => m.Name)
            .Where(name => ChangingVerbs.Any(verb => name.StartsWith(verb, StringComparison.Ordinal)));

        Assert.Empty(changing);
    }
}
