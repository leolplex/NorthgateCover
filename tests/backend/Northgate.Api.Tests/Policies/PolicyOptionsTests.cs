using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Northgate.Api.Tests.Infrastructure;

namespace Northgate.Api.Tests.Policies;

/// <summary>The issue form reads its limits from the server, never hard-coded (003 FR-010).</summary>
public class PolicyOptionsTests(NorthgateApiFactory factory) : IClassFixture<NorthgateApiFactory>
{
    [Fact]
    [Trait("Spec", "003:FR-010")]
    [Trait("Spec", "003:EC-011")]
    public async Task The_policy_options_give_the_agent_name_limit()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/api/policy-options", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var options = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("""{"agentNameMaxLength":100}""", options.GetRawText());
    }
}
