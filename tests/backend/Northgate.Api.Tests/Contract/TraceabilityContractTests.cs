namespace Northgate.Api.Tests.Contract;

/// <summary>
/// The running API matches especificacion/009-traceability/contracts/openapi.yaml: the
/// cancellation request carries the reason, as a required property (009:FR-002).
/// </summary>
public partial class OpenApiContractTests
{
    [Fact]
    [Trait("Spec", "009:FR-002")]
    public async Task Feature_009_cancelPolicy_request_matches_the_contract()
    {
        var contract = await LoadContract(Path.Combine(SpecificationRoot(), "009-traceability", "contracts", "openapi.yaml"));
        var generated = await Generated();

        AssertSameShape(
            "cancelPolicy request",
            Operation(contract, "cancelPolicy").RequestBody!.Content!.Values.First().Schema!,
            Operation(generated, "cancelPolicy").RequestBody!.Content!.Values.First().Schema!);
    }
}
