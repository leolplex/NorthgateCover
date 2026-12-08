using Microsoft.OpenApi;

namespace Northgate.Api.Tests.Contract;

/// <summary>
/// The running API matches especificacion/011-case-view/contracts/openapi.yaml: the quote search
/// page and its items (011:FR-009).
/// </summary>
public partial class OpenApiContractTests
{
    private static Task<OpenApiDocument> Contract011() =>
        LoadContract(Path.Combine(SpecificationRoot(), "011-case-view", "contracts", "openapi.yaml"));

    [Fact]
    [Trait("Spec", "011:FR-009")]
    public async Task Feature_011_searchQuotes_matches_the_contract()
    {
        var contract = await Contract011();
        var generated = await Generated();

        var contractPage = ResponseSchema(contract, "searchQuotes", "200");
        var generatedPage = ResponseSchema(generated, "searchQuotes", "200");
        AssertSameShape("QuoteSearchPage", contractPage, generatedPage);
        AssertSameShape("QuoteSearchItem", contractPage.Properties!["items"].Items!, generatedPage.Properties!["items"].Items!);
        AssertSameShape("Problem (400)", ResponseSchema(contract, "searchQuotes", "400"), ResponseSchema(generated, "searchQuotes", "400"));
    }
}
