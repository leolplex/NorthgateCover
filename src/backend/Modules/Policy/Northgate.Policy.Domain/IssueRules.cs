using System.Globalization;
using Northgate.Policy.Contracts;

namespace Northgate.Policy.Domain;

/// <summary>
/// The rules a quote and an agent must meet for a policy to be issued (003 FR-003, FR-010,
/// FR-018, EC-011, EC-012). "Not found" and "already issued" are the use case's checks.
/// </summary>
public static class IssueRules
{
    /// <summary>Longest agent name, after trimming (003 FR-010).</summary>
    public static readonly int AgentNameMaxLength = 100;

    private const string AgentNameField = "agentName";

    /// <summary>The agent's name trimmed, or the error it breaks.</summary>
    public static (string? Name, PolicyError? Error) CheckAgentName(string? agentName)
    {
        var name = agentName?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            return (null, new PolicyError(PolicyErrorCode.AgentNameRequired, AgentNameField, PolicyErrorCode.Messages.AgentNameRequired));
        }
        if (name.Length > AgentNameMaxLength)
        {
            var message = PolicyErrorCode.Messages.AgentNameTooLong
                .Replace("{agentNameMaxLength}", AgentNameMaxLength.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
            return (null, new PolicyError(PolicyErrorCode.AgentNameTooLong, AgentNameField, message));
        }
        return (name, null);
    }
}
