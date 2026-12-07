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

        string[] published =
        [
            "GET /api/policy-options getPolicyOptions 200",
            "GET /api/quotes/{reference} getQuoteToIssue 200,404,500",
            "POST /api/policies issuePolicy 201,400,409,422,500",
        ];
        Assert.All(published, operation => Assert.Contains(operation, contract));
        Assert.All(published, operation => Assert.Contains(operation, generated));
    }

    [Fact]
    [Trait("Spec", "003:FR-016")]
    public async Task Feature_003_response_schemas_match_the_contract()
    {
        var contract = await Contract003();
        var generated = await Generated();

        AssertSameShape("PolicyOptions", ResponseSchema(contract, "getPolicyOptions", "200"), ResponseSchema(generated, "getPolicyOptions", "200"));

        var contractLookup = ResponseSchema(contract, "getQuoteToIssue", "200");
        var generatedLookup = ResponseSchema(generated, "getQuoteToIssue", "200");
        AssertSameShape("QuoteToIssue", contractLookup, generatedLookup);
        AssertSameShape("Quote", contractLookup.Properties!["quote"], generatedLookup.Properties!["quote"], await Added008("Quote"));
        foreach (var status in new[] { "404", "500" })
        {
            AssertSameShape($"Problem ({status})", ResponseSchema(contract, "getQuoteToIssue", status), ResponseSchema(generated, "getQuoteToIssue", status));
        }

        var contractPolicy = ResponseSchema(contract, "issuePolicy", "201");
        var generatedPolicy = ResponseSchema(generated, "issuePolicy", "201");
        AssertSameShape("Policy", contractPolicy, generatedPolicy);
        AssertSameShape("PolicyVersion", contractPolicy.Properties!["versions"].Items!, generatedPolicy.Properties!["versions"].Items!);
        AssertSameShape("PremiumBreakdown", contractPolicy.Properties!["versions"].Items!.Properties!["breakdown"], generatedPolicy.Properties!["versions"].Items!.Properties!["breakdown"]);
        // 009 adds recordedOn to every movement (009:FR-004).
        AssertSameShape("PremiumMovement", contractPolicy.Properties!["movements"].Items!, generatedPolicy.Properties!["movements"].Items!, ["recordedOn"]);

        foreach (var status in new[] { "400", "409", "422", "500" })
        {
            AssertSameShape($"Problem ({status})", ResponseSchema(contract, "issuePolicy", status), ResponseSchema(generated, "issuePolicy", status));
        }
    }
}
