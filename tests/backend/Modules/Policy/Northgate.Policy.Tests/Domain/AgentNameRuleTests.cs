using Northgate.Policy.Contracts;
using Northgate.Policy.Domain;

namespace Northgate.Policy.Tests.Domain;

/// <summary>
/// The agent's name is required, trimmed, and at most 100 characters; it is recorded as
/// trimmed (003 FR-010, EC-011).
/// </summary>
public sealed class AgentNameRuleTests
{
    private static readonly PolicyError _required = new("AGENT_NAME_REQUIRED", "agentName", "Enter your name.");
    private static readonly PolicyError _tooLong = new("AGENT_NAME_TOO_LONG", "agentName", "Your name must be 100 characters or fewer.");

    [Theory]
    [Trait("Spec", "003:FR-010")]
    [Trait("Spec", "003:EC-011")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void A_missing_or_blank_name_is_required(string? agentName)
    {
        Assert.Equal((null, _required), IssueRules.CheckAgentName(agentName));
    }

    [Fact]
    [Trait("Spec", "003:FR-010")]
    [Trait("Spec", "003:EC-011")]
    public void A_name_of_100_characters_is_accepted_and_101_is_too_long()
    {
        Assert.Equal((new string('A', 100), null), IssueRules.CheckAgentName(new string('A', 100)));
        Assert.Equal((null, _tooLong), IssueRules.CheckAgentName(new string('A', 101)));
        Assert.Equal((new string('A', 100), null), IssueRules.CheckAgentName($"  {new string('A', 100)}  "));
        Assert.Equal(100, IssueRules.AgentNameMaxLength);
    }

    [Fact]
    [Trait("Spec", "003:FR-010")]
    [Trait("Spec", "003:EC-011")]
    public void A_name_is_recorded_trimmed()
    {
        Assert.Equal(("Ana", null), IssueRules.CheckAgentName("  Ana  "));
        Assert.Equal(("Ana Garcia", null), IssueRules.CheckAgentName("Ana Garcia"));
    }
}
