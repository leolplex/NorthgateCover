using System.Text.RegularExpressions;

namespace Northgate.Tests.Shared;

/// <summary>
/// Reads the error catalogues, especificacion/*/contracts/error-codes.md, the same way in every
/// test project that links this file (010 research R-2): one row per code,
/// "| `CODE` | field | http | when | message | spec |". An em-dash HTTP cell marks a client-only
/// code, which the frontend raises when it cannot read a Problem.
/// </summary>
internal static partial class ErrorCatalogue
{
    internal sealed record Row(string Code, string Http, string Message);

    internal static IReadOnlyList<Row> Read(string path) =>
        File.ReadLines(path)
            .Select(line => CatalogueRow().Match(line))
            .Where(row => row.Success)
            .Select(row => row.Groups["rest"].Value.Split('|'))
            .Select(cells => new Row(
                Code: cells[0].Trim().Trim('`'),
                Http: cells[2].Trim(),
                Message: cells[4].Trim()))
            .ToList();

    internal static bool IsServerCode(this Row row) => row.Http != "—";

    [GeneratedRegex(@"^\|\s*(?<rest>`[A-Z_]+`.*)$")]
    private static partial Regex CatalogueRow();
}
