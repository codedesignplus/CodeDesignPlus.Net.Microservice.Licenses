using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects;
using CodeDesignPlus.Net.ValueObjects.Financial;
using CodeDesignPlus.Net.Core.Abstractions.Attributes;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.Package.DataTransferObjects;

/// <summary>
/// An attribute a fixed package adds to the license.
/// </summary>
/// <param name="Key">The key of the attribute, as the platform reads it. <example>assemblies_number_meetings</example></param>
/// <param name="Value">The value, as text. <example>3</example></param>
/// <param name="Combine">How it combines with the same attribute of the license and of other packages: <c>Sum</c> adds the values, <c>Max</c> keeps the greatest and <c>Or</c> turns on a yes/no. <example>Sum</example></param>
public sealed record PackageAttributeInput(string Key, string Value, AttributeCombination Combine)
{
    /// <summary>
    /// El atributo del dominio.
    /// </summary>
    /// <returns>El atributo.</returns>
    public PackageAttribute ToAttribute() => new(Key ?? string.Empty, Value ?? string.Empty, Combine);
}

/// <summary>
/// A tier of a component, with its price in major units.
/// </summary>
/// <param name="Value">The value of the tier; in a volume component, the quantity from which the tier applies. <example>200</example></param>
/// <param name="Price">The price of the tier, in major units; in a volume component, the price of each unit delivered. <example>880000</example></param>
public sealed record PackageTierInput(long Value, decimal Price);

/// <summary>
/// A component of a configurable package: something the buyer chooses, with its price in major units.
/// </summary>
/// <param name="Key">The key of the attribute the component sets. <example>assemblies_max_participants</example></param>
/// <param name="Kind"><c>Quantity</c>: a number between <c>min</c> and <c>max</c>. <c>Tiered</c>: one of the tiers. <c>Toggle</c>: yes or no. <c>Volume</c>: a quantity priced by volume tiers. <example>Tiered</example></param>
/// <param name="Combine">How it combines with the same attribute of the license and of other packages: <c>Sum</c>, <c>Max</c> or <c>Or</c>. <example>Max</example></param>
/// <param name="Min">The minimum of a quantity. <example>0</example></param>
/// <param name="Max">The maximum of a quantity. <example>0</example></param>
/// <param name="Step">The step of a quantity. <example>0</example></param>
/// <param name="Default">The value chosen by default. <example>100</example></param>
/// <param name="UnitPrice">The price of one unit of a quantity, or of the yes of a toggle, in major units. <example>0</example></param>
/// <param name="PerUnitOf">The key of the quantity whose units multiply the price; empty when the price is not multiplied. <example>assemblies_number_meetings</example></param>
/// <param name="EnableKey">The key of the yes/no attribute a quantity greater than zero turns on. <example>assemblies_virtual_enable</example></param>
/// <param name="Required">Whether a toggle is always on. <example>false</example></param>
/// <param name="Tiers">The tiers of a tiered or volume component.</param>
public sealed record PackageComponentInput(string Key, PackageComponentKind Kind, AttributeCombination Combine, [property: NotMoney] long Min, [property: NotMoney] long Max, [property: NotMoney] long Step, [property: NotMoney] long Default, decimal UnitPrice, string? PerUnitOf, string? EnableKey, bool Required, List<PackageTierInput>? Tiers)
{
    /// <summary>
    /// In a volume component, how many units of the attribute each chosen unit delivers and charges. Optional: 1 when omitted.
    /// </summary>
    /// <example>1</example>
    [NotMoney]
    public long? Multiplier { get; init; }

    /// <summary>
    /// In a volume component, whether what it delivers is used up: extending it means buying more units. Optional: no when omitted.
    /// </summary>
    /// <example>false</example>
    public bool? Consumable { get; init; }

    /// <summary>
    /// El componente del dominio con los precios en unidades mínimas.
    /// </summary>
    /// <param name="currency">La moneda del paquete.</param>
    /// <param name="decimalDigits">Los decimales de la moneda.</param>
    /// <returns>El componente.</returns>
    public PackageComponent ToComponent(string currency, short decimalDigits) => new(
        Key ?? string.Empty,
        Kind,
        Combine,
        Min,
        Max,
        Step,
        Default,
        new MoneyInput(UnitPrice, currency).ToMoney(decimalDigits),
        PerUnitOf,
        EnableKey,
        Required,
        [.. (Tiers ?? []).Select(x => new PackageTier(x.Value, new MoneyInput(x.Price, currency).ToMoney(decimalDigits)))])
    {
        Multiplier = Multiplier,
        Consumable = Consumable
    };
}

/// <summary>
/// An add-on package chosen in a purchase, a renewal or a quote.
/// </summary>
/// <param name="PackageId">The identifier of the package in the catalog. <example>7390a001-0000-4000-8000-000000000001</example></param>
/// <param name="Selections">The value chosen for each component, as text by key; empty for a fixed package. Missing components take their default. <example>{}</example></param>
public sealed record PackageSelectionInput(Guid PackageId, Dictionary<string, string>? Selections);
