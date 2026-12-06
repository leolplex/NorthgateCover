using System.Xml.Linq;
using Northgate.BuildingBlocks.Calendar;
using Northgate.BuildingBlocks.Rating;
using Northgate.Quoting.Contracts;
using Northgate.Quoting.Domain;
using Northgate.Quoting.Infrastructure.Persistence;

namespace Northgate.ArchitectureTests;

/// <summary>
/// The R01 code sits where data-model.md places it: the quote capability in the Quoting module's
/// parts, the calendar, rating rules and money in the building blocks (002 FR-007, FR-010,
/// EC-006), and the pure projects depend on no NuGet package.
/// </summary>
public sealed class LayoutTests
{
    public static TheoryData<Type, string> Placements => new()
    {
        { typeof(Quote), "Northgate.Quoting.Domain" },
        { typeof(QuoteRequestValidator), "Northgate.Quoting.Domain" },
        { typeof(QuoteErrorCode), "Northgate.Quoting.Contracts" },
        { typeof(IQuotingModule), "Northgate.Quoting.Contracts" },
        { typeof(QuotingDbContext), "Northgate.Quoting.Infrastructure" },
        { typeof(BusinessCalendar), "Northgate.BuildingBlocks" },
        { typeof(PremiumCalculator), "Northgate.BuildingBlocks" },
        { typeof(RateTable), "Northgate.BuildingBlocks" },
        { typeof(BuildingBlocks.Money.Money), "Northgate.BuildingBlocks" },
    };

    public static TheoryData<string> PureProjects =>
    [
        "src/backend/BuildingBlocks/Northgate.BuildingBlocks/Northgate.BuildingBlocks.csproj",
        "src/backend/Modules/Quoting/Northgate.Quoting.Contracts/Northgate.Quoting.Contracts.csproj",
        "src/backend/Modules/Quoting/Northgate.Quoting.Domain/Northgate.Quoting.Domain.csproj",
    ];

    [Theory]
    [MemberData(nameof(Placements))]
    [Trait("Spec", "002:FR-007")]
    [Trait("Spec", "002:FR-010")]
    [Trait("Spec", "002:EC-006")]
    public void Each_R01_type_lives_in_its_module_part_or_building_block(Type type, string assembly)
    {
        Assert.Equal(assembly, type.Assembly.GetName().Name);
    }

    [Theory]
    [MemberData(nameof(PureProjects))]
    [Trait("Spec", "002:FR-010")]
    public void Building_blocks_and_Quoting_contracts_and_domain_reference_no_package(string project)
    {
        var path = Path.Combine(RepoRoot(), project);

        var packages = XDocument.Load(path).Descendants()
            .Where(element => element.Name.LocalName is "PackageReference" or "FrameworkReference")
            .Select(element => (string?)element.Attribute("Include"));

        Assert.Empty(packages);
    }

    [Fact]
    [Trait("Spec", "002:FR-010")]
    public void The_pure_assemblies_load_only_the_runtime_and_each_other()
    {
        var offending = new[] { typeof(BusinessCalendar), typeof(QuoteErrorCode), typeof(Quote) }
            .Select(type => type.Assembly)
            .SelectMany(assembly => assembly.GetReferencedAssemblies()
                .Select(reference => reference.Name!)
                .Where(name => !(name.StartsWith("System", StringComparison.Ordinal)
                    || name is "netstandard" or "mscorlib"
                    || name.StartsWith("Northgate.", StringComparison.Ordinal)))
                .Select(name => $"{assembly.GetName().Name} -> {name}"));

        Assert.Empty(offending);
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Northgate.slnx")))
        {
            directory = directory.Parent;
        }
        return directory?.FullName ?? throw new InvalidOperationException("Northgate.slnx not found above the test output.");
    }
}
