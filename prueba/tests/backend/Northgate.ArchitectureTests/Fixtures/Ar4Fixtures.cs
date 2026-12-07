// Fixtures for the AR-4 self-test, placed by namespace under
// Northgate.ArchitectureTests.Fixtures.Ar4. Several namespaces in one file on purpose.
#pragma warning disable IDE0161 // file-scoped namespace
using Northgate.ArchitectureTests.Fixtures.Ar4.BuildingBlocks.Calendar;
using Northgate.ArchitectureTests.Fixtures.Ar4.BuildingBlocks.Rating;
using Northgate.ArchitectureTests.Fixtures.Ar4.Quoting.Application;
using Northgate.ArchitectureTests.Fixtures.Ar4.Quoting.Contracts;
using Northgate.ArchitectureTests.Fixtures.Ar4.Quoting.Domain;

namespace Northgate.ArchitectureTests.Fixtures.Ar4.BuildingBlocks.Rating
{
    /// <summary>A value type the contracts expose: allowed in the host.</summary>
    public enum BusinessType
    {
        Office,
    }

    public static class PremiumCalculator
    {
        /// <summary>Breaks AR-4: a public const is copied into callers, out of the rules' sight.</summary>
        public const decimal MinimumPremium = 150m;

        public static decimal Calculate(decimal insuredValue) => insuredValue / 1000m;
    }

    /// <summary>A building-block value the contracts do not expose: not allowed in the host.</summary>
    public sealed record DateWindow(DateOnly Min, DateOnly Max);
}

namespace Northgate.ArchitectureTests.Fixtures.Ar4.BuildingBlocks.Calendar
{
    public static class BusinessCalendar
    {
        public static readonly int StartDateWindowDays = 60;
    }
}

namespace Northgate.ArchitectureTests.Fixtures.Ar4.Quoting.Contracts
{
    public interface IQuotingModule
    {
        BusinessType DefaultType();
    }
}

namespace Northgate.ArchitectureTests.Fixtures.Ar4.Quoting.Domain
{
    public sealed class Quote
    {
        public decimal Premium { get; init; }
    }
}

namespace Northgate.ArchitectureTests.Fixtures.Ar4.Quoting.Application
{
    public static class QuoteUseCase
    {
        public static int Run() => 1;
    }
}

namespace Northgate.ArchitectureTests.Fixtures.Ar4.Api
{
    /// <summary>Allowed: contracts and the value types they expose.</summary>
    public static class CompliantEndpoint
    {
        public static BusinessType Handle(IQuotingModule quoting) => quoting.DefaultType();
    }

    /// <summary>Breaks AR-4: the host prices a quote itself (002 US3-AS5).</summary>
    public static class PricingEndpoint
    {
        public static decimal Handle(decimal insuredValue) => PremiumCalculator.Calculate(insuredValue);
    }

    /// <summary>Breaks AR-4: the host runs a use case without the module's contracts.</summary>
    public static class UseCaseEndpoint
    {
        public static int Handle() => QuoteUseCase.Run();
    }

    /// <summary>Breaks AR-4: the host works out the start-date window from a calendar limit.</summary>
    public static class WindowEndpoint
    {
        public static DateOnly Latest(DateOnly today) => today.AddDays(BusinessCalendar.StartDateWindowDays);
    }

    /// <summary>Breaks AR-4: the host uses a building block the contracts do not expose.</summary>
    public static class DateWindowEndpoint
    {
        public static DateWindow Handle(DateOnly today) => new(today, today);
    }

    /// <summary>Breaks AR-4: the host reads a domain type.</summary>
    public static class DomainEndpoint
    {
        public static decimal Handle(Quote quote) => quote.Premium;
    }
}
