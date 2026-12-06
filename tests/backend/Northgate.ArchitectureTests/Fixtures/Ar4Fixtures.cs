// Fixtures for the AR-4 self-test, placed by namespace under
// Northgate.ArchitectureTests.Fixtures.Ar4. Several namespaces in one file on purpose.
#pragma warning disable IDE0161 // file-scoped namespace
using Northgate.ArchitectureTests.Fixtures.Ar4.BuildingBlocks.Rating;
using Northgate.ArchitectureTests.Fixtures.Ar4.Quoting.Application;
using Northgate.ArchitectureTests.Fixtures.Ar4.Quoting.Contracts;

namespace Northgate.ArchitectureTests.Fixtures.Ar4.BuildingBlocks.Rating
{
    public enum BusinessType
    {
        Office,
    }

    public static class PremiumCalculator
    {
        public static decimal Calculate(decimal insuredValue) => insuredValue / 1000m;
    }
}

namespace Northgate.ArchitectureTests.Fixtures.Ar4.Quoting.Contracts
{
    public interface IQuotingModule
    {
        BusinessType DefaultType();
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
}
