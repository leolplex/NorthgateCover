using Microsoft.OpenApi;

namespace Northgate.Api.Tests.Contract;

/// <summary>
/// The running API matches especificacion/003-issue-policy/contracts/openapi.yaml: its
/// operations, status codes and response shapes (003 FR-016, research P-11).
/// </summary>
public partial class OpenApiContractTests
{
    private static Task<OpenApiDocument> Contract003() =>
        LoadContract(Path.Combine(SpecificationRoot(), "003-issue-policy", "contracts", "openapi.yaml"));

    [Fact]
    [Trait("Spec", "003:FR-016")]
    public async Task Feature_003_operations_are_published_as_contracted()
    {
        var contract = Operations(await Contract003());
        var generated = Operations(await Generated());

        // getQuoteToIssue arrives with US3 (T017).
        Assert.Contains("GET /api/policy-options getPolicyOptions 200", contract);
        Assert.Contains("GET /api/policy-options getPolicyOptions 200", generated);
    }

    [Fact]
    [Trait("Spec", "003:FR-016")]
    public async Task Feature_003_response_schemas_match_the_contract()
    {
        var contract = await Contract003();
        var generated = await Generated();

        AssertSameShape("PolicyOptions", ResponseSchema(contract, "getPolicyOptions", "200"), ResponseSchema(generated, "getPolicyOptions", "200"));
    }
}
