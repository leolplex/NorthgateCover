using Northgate.Domain.Rating;

namespace Northgate.Api.Quotes;

/// <summary>A business type the form can offer (contracts/openapi.yaml BusinessTypeOption).</summary>
public sealed record BusinessTypeOptionDto(BusinessType Code, string Name, decimal RatePerThousand);

/// <summary>Values and limits the quote form needs (contracts/openapi.yaml QuoteOptions).</summary>
public sealed record QuoteOptionsDto(
    DateOnly Today,
    DateOnly StartDateMin,
    DateOnly StartDateMax,
    decimal InsuredValueMin,
    decimal InsuredValueMax,
    IReadOnlyList<BusinessTypeOptionDto> BusinessTypes);
