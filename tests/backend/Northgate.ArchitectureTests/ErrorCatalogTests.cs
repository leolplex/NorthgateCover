using System.Reflection;
using System.Text.RegularExpressions;
using Northgate.Api.Errors;
using Northgate.Policy.Contracts;
using Northgate.Quoting.Contracts;

namespace Northgate.ArchitectureTests;

/// <summary>
/// The error catalogue still matches the code after the move (002 FR-012, EC-004): every server
/// code in 001's error-codes.md, with its message, is a QuoteErrorCode constant or a
/// ProblemResults host code, and nothing else is, except codes a later feature's catalogue
/// gives the Quoting module (008 reviews, with the 003 codes it reuses) with the same message.
/// Read by reflection, so it follows the constants wherever they live;
/// scripts/check-error-catalog.ps1 does the same from source and also covers the frontend.
/// </summary>
public sealed partial class ErrorCatalogTests
{
    private const string Catalog = "especificacion/001-quote/contracts/error-codes.md";

    [Fact]
    [Trait("Spec", "002:FR-012")]
    [Trait("Spec", "002:EC-004")]
    public void Every_server_code_and_message_in_the_catalogue_is_in_the_backend_and_nothing_else_is()
    {
        var catalogue = ServerCodesInCatalogue(RepoFiles.Path(Catalog));
        var backend = QuotingCodes().Concat(HostCodes()).ToDictionary();
        var later = Directory.GetFiles(RepoFiles.Path("especificacion"), "error-codes.md", SearchOption.AllDirectories)
            .SelectMany(ServerCodesInCatalogue)
            .ToLookup(code => code.Key, code => code.Value);

        Assert.NotEmpty(catalogue);
        Assert.All(catalogue, code => Assert.Equal(code.Value, backend.GetValueOrDefault(code.Key)));
        Assert.All(
            backend.Where(code => !catalogue.ContainsKey(code.Key)),
            code => Assert.Contains(code.Value, later[code.Key]));
    }

    /// <summary>
    /// The other way for 008, so the loosened check above cannot hide a catalogued code with no
    /// constant: every server code in 008's catalogue is a Quoting or Policy constant (008 T007).
    /// </summary>
    [Fact]
    [Trait("Spec", "002:EC-004")]
    [Trait("Spec", "008:FR-005")]
    public void Every_server_code_in_the_008_catalogue_is_a_module_constant()
    {
        var catalogue = ServerCodesInCatalogue(RepoFiles.Path("especificacion/008-quote-review/contracts/error-codes.md"));
        var constants = Constants(typeof(QuoteErrorCode)).Values.Concat(Constants(typeof(PolicyErrorCode)).Values).ToHashSet();

        Assert.NotEmpty(catalogue);
        Assert.All(catalogue.Keys, code => Assert.Contains(code, constants));
    }

    /// <summary>Rows "| `CODE` | field | http | when | message | spec |"; an em-dash HTTP cell is client-only.</summary>
    private static Dictionary<string, string> ServerCodesInCatalogue(string path) =>
        File.ReadLines(path)
            .Select(line => CatalogueRow().Match(line))
            .Where(row => row.Success)
            .Select(row => row.Groups["rest"].Value.Split('|'))
            .Select(cells => (Code: cells[0].Trim().Trim('`'), Http: cells[2].Trim(), Message: cells[4].Trim()))
            .Where(row => row.Http != "—")
            .ToDictionary(row => row.Code, row => row.Message);

    /// <summary>QuoteErrorCode.X holds the code; QuoteErrorCode.Messages.X its message.</summary>
    private static IEnumerable<KeyValuePair<string, string>> QuotingCodes()
    {
        var messages = Constants(typeof(QuoteErrorCode.Messages));
        return Constants(typeof(QuoteErrorCode))
            .Select(code => KeyValuePair.Create(code.Value, messages[code.Key]));
    }

    /// <summary>ProblemResults.X holds an UPPER_CASE code when ProblemResults.XMessage exists.</summary>
    private static IEnumerable<KeyValuePair<string, string>> HostCodes()
    {
        var constants = Constants(typeof(ProblemResults));
        return constants
            .Where(c => UpperCaseCode().IsMatch(c.Value) && constants.ContainsKey(c.Key + "Message"))
            .Select(c => KeyValuePair.Create(c.Value, constants[c.Key + "Message"]));
    }

    private static Dictionary<string, string> Constants(Type type) =>
        type.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field is { IsLiteral: true } && field.FieldType == typeof(string))
            .ToDictionary(field => field.Name, field => (string)field.GetRawConstantValue()!);

    [GeneratedRegex(@"^\|\s*(?<rest>`[A-Z_]+`.*)$")]
    private static partial Regex CatalogueRow();

    [GeneratedRegex("^[A-Z][A-Z_]+$")]
    private static partial Regex UpperCaseCode();
}
