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

    [Fact]
    [Trait("Spec", "009:FR-004")]
    public async Task Feature_009_every_movement_carries_its_business_date()
    {
        var contract = await LoadContract(Path.Combine(SpecificationRoot(), "009-traceability", "contracts", "openapi.yaml"));
        var added = contract.Components!.Schemas!["PremiumMovementAddition"];
        var movement = ResponseSchema(await Generated(), "getPolicy", "200").Properties!["movements"].Items!;

        Assert.All(added.Required!, name => Assert.Contains(name, movement.Required ?? new HashSet<string>()));
        Assert.All(added.Properties!.Keys, name => Assert.Contains(name, movement.Properties!.Keys));
    }
}
