using Microsoft.OpenApi;

namespace Northgate.Api.Tests.Contract;

/// <summary>
/// The running API matches especificacion/008-quote-review/contracts/openapi.yaml: the review
/// on every Quote and the threshold in the quote options (008:FR-002).
/// </summary>
public partial class OpenApiContractTests
{
    private static Task<OpenApiDocument> Contract008() =>
        LoadContract(Path.Combine(SpecificationRoot(), "008-quote-review", "contracts", "openapi.yaml"));

    /// <summary>The properties 008's contract adds to an earlier schema (Quote or QuoteOptions).</summary>
    private static async Task<IEnumerable<string>> Added008(string schema)
    {
        var components = (await Contract008()).Components!.Schemas!;
        return schema switch
        {
            "Quote" => ["review"],
            "QuoteOptions" => components["QuoteOptionsAddition"].Properties!.Keys,
            _ => [],
        };
    }

    [Fact]
    [Trait("Spec", "008:FR-002")]
    public async Task Feature_008_review_and_threshold_match_the_contract()
    {
        var contract = (await Contract008()).Components!.Schemas!;
        var generated = await Generated();

        var quote = ResponseSchema(generated, "createQuote", "201");
        AssertSameShape("QuoteReview", contract["QuoteReview"], quote.Properties!["review"]);
        AssertSameShape(
            "QuoteReview (lookup)",
            contract["QuoteReview"],
            ResponseSchema(generated, "getQuoteToIssue", "200").Properties!["quote"].Properties!["review"]);
        Assert.Contains("reviewThreshold", ResponseSchema(generated, "getQuoteOptions", "200").Required ?? new HashSet<string>());
    }

    [Fact]
    [Trait("Spec", "008:FR-003")]
    public async Task Feature_008_reviewQuote_request_and_response_match_the_contract()
    {
        var contract = await Contract008();
        var generated = await Generated();

        AssertSameShape(
            "reviewQuote request",
            Operation(contract, "reviewQuote").RequestBody!.Content!.Values.First().Schema!,
            Operation(generated, "reviewQuote").RequestBody!.Content!.Values.First().Schema!);
        AssertSameShape(
            "reviewQuote 200 (Quote)",
            ResponseSchema(generated, "createQuote", "201"),
            ResponseSchema(generated, "reviewQuote", "200"));
    }
}
