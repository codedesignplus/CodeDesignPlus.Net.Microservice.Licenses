using CodeDesignPlus.Net.Microservice.Licenses.Application.License.DataTransferObjects;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ServiceDomain;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects;
using CodeDesignPlus.Net.Core.Abstractions.Attributes;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.Package.DataTransferObjects;

/// <summary>
/// An add-on package of the catalog: extra features a residential complex buys on top of its license. Amounts are in minor units of <c>currency</c> and the tax rate in basis points.
/// </summary>
public class PackageDto : IDtoBase
{
    /// <summary>
    /// The identifier of the package.
    /// </summary>
    /// <example>7390a001-0000-4000-8000-000000000001</example>
    public Guid Id { get; set; }

    /// <summary>
    /// The name of the package.
    /// </summary>
    /// <example>Virtual Básico</example>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The one-line pitch of the package.
    /// </summary>
    /// <example>Virtual room for 3 assemblies, 12 council meetings and 4 committee meetings a year, with recording of the assemblies.</example>
    public string ShortDescription { get; set; } = string.Empty;

    /// <summary>
    /// What the package includes and how long it lasts.
    /// </summary>
    /// <example>Virtual meeting room for the residential complex for 12 months from the purchase; with an annual license, it ends together with the license.</example>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The icon of the package.
    /// </summary>
    public Icon Icon { get; set; } = null!;

    /// <summary>
    /// Whether the package can be bought.
    /// </summary>
    /// <example>true</example>
    public bool IsActive { get; set; }

    /// <summary>
    /// Whether the screens highlight the package.
    /// </summary>
    /// <example>false</example>
    public bool IsPopular { get; set; }

    /// <summary>
    /// Whether the package is public.
    /// </summary>
    /// <example>true</example>
    public bool ShowInLandingPage { get; set; }

    /// <summary>
    /// For a private package, the tenants it is offered to.
    /// </summary>
    public List<LicenseOfferDto> OfferedTo { get; set; } = [];

    /// <summary>
    /// <c>Fixed</c> or <c>Configurable</c>.
    /// </summary>
    /// <example>Fixed</example>
    public PackageKind Kind { get; set; }

    /// <summary>
    /// The ISO 4217 currency of the amounts.
    /// </summary>
    /// <example>COP</example>
    public string Currency { get; set; } = string.Empty;

    /// <summary>
    /// The price of a fixed package, or the starting price of a configurable one, before tax.
    /// </summary>
    /// <example>199000000</example>
    public long BasePrice { get; set; }

    /// <summary>
    /// The lowest price a configurable package is sold for, before tax; zero for none.
    /// </summary>
    /// <example>0</example>
    public long MinimumPrice { get; set; }

    /// <summary>
    /// Whether the package is taxed, excluded or exempt.
    /// </summary>
    /// <example>Taxed</example>
    public TaxTreatment TaxTreatment { get; set; }

    /// <summary>
    /// The tax rate, in basis points.
    /// </summary>
    /// <example>1900</example>
    public int TaxBasisPoints { get; set; }

    /// <summary>
    /// The legal basis of an excluded or exempt package; null when it is taxed.
    /// </summary>
    public string? TaxLegalBasis { get; set; }

    /// <summary>
    /// The concept the electronic invoice of the package carries.
    /// </summary>
    /// <example>Sala virtual de reuniones Kappali (SaaS), paquete Virtual Básico</example>
    public string InvoiceConcept { get; set; } = string.Empty;

    /// <summary>
    /// The attributes a fixed package adds to the license.
    /// </summary>
    public List<PackageAttributeDto> Attributes { get; set; } = [];

    /// <summary>
    /// The components the buyer chooses in a configurable package.
    /// </summary>
    public List<PackageComponentDto> Components { get; set; } = [];

    /// <summary>
    /// The price of a fixed package, or of a configurable one with its default values.
    /// </summary>
    public PackagePriceDto Price { get; set; } = new();

    /// <summary>
    /// Whether the package is used up: whoever already has it extends it by adding units and pays only what is added.
    /// </summary>
    /// <example>false</example>
    public bool IsConsumable { get; set; }

    /// <summary>
    /// El paquete del catálogo para la pantalla.
    /// </summary>
    /// <param name="package">El paquete.</param>
    /// <returns>El DTO.</returns>
    public static PackageDto From(PackageAggregate package) => new()
    {
        Id = package.Id,
        Name = package.Name,
        ShortDescription = package.ShortDescription,
        Description = package.Description,
        Icon = package.Icon,
        IsActive = package.IsActive,
        IsPopular = package.IsPopular,
        ShowInLandingPage = package.ShowInLandingPage,
        OfferedTo = [.. package.OfferedTo.Select(x => new LicenseOfferDto { TenantId = x.TenantId, TenantName = x.TenantName, OfferedBy = x.OfferedBy, OfferedAt = x.OfferedAt })],
        Kind = package.Kind,
        Currency = package.Currency,
        BasePrice = package.BasePrice.Amount,
        MinimumPrice = package.MinimumPrice.Amount,
        TaxTreatment = package.TaxTreatment,
        TaxBasisPoints = package.TaxBasisPoints,
        TaxLegalBasis = package.TaxLegalBasis,
        InvoiceConcept = package.InvoiceConcept,
        Attributes = [.. package.Attributes.Select(PackageAttributeDto.From)],
        Components = [.. package.Components.Select(PackageComponentDto.From)],
        Price = DefaultPrice(package),
        IsConsumable = package.IsConsumable
    };

    private static PackagePriceDto DefaultPrice(PackageAggregate package)
    {
        try
        {
            var quote = PackagePricing.Quote(package, null);

            return new PackagePriceDto { SubTotal = quote.SubTotal.Amount, Tax = quote.Tax.Amount, Total = quote.Total.Amount };
        }
        catch (CodeDesignPlus.Net.Exceptions.CodeDesignPlusException)
        {
            // Un configurable cuyos valores por defecto no cobran nada (todo en cero, sin base ni mínimo): «desde $0».
            return new PackagePriceDto();
        }
    }
}

/// <summary>
/// An attribute a package adds to the license.
/// </summary>
public class PackageAttributeDto
{
    /// <summary>
    /// The key of the attribute, as the platform reads it.
    /// </summary>
    /// <example>assemblies_number_meetings</example>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// The value, as text.
    /// </summary>
    /// <example>3</example>
    public string Value { get; set; } = string.Empty;

    /// <summary>
    /// How it combines with the same attribute of the license: <c>Sum</c>, <c>Max</c> or <c>Or</c>.
    /// </summary>
    /// <example>Sum</example>
    public AttributeCombination Combine { get; set; }

    /// <summary>
    /// El atributo para la pantalla.
    /// </summary>
    /// <param name="attribute">El atributo.</param>
    /// <returns>El DTO.</returns>
    public static PackageAttributeDto From(PackageAttribute attribute) => new() { Key = attribute.Key, Value = attribute.Value, Combine = attribute.Combination };
}

/// <summary>
/// A component of a configurable package: something the buyer chooses, with its price.
/// </summary>
public class PackageComponentDto
{
    /// <summary>
    /// The key of the attribute the component sets.
    /// </summary>
    /// <example>assemblies_max_participants</example>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// <c>Quantity</c>, <c>Tiered</c>, <c>Toggle</c> or <c>Volume</c>.
    /// </summary>
    /// <example>Tiered</example>
    public PackageComponentKind Kind { get; set; }

    /// <summary>
    /// How it combines with the same attribute of the license: <c>Sum</c>, <c>Max</c> or <c>Or</c>.
    /// </summary>
    /// <example>Max</example>
    public AttributeCombination Combine { get; set; }

    /// <summary>
    /// The minimum of a quantity.
    /// </summary>
    /// <example>0</example>
    [NotMoney]
    public long Min { get; set; }

    /// <summary>
    /// The maximum of a quantity.
    /// </summary>
    /// <example>6</example>
    [NotMoney]
    public long Max { get; set; }

    /// <summary>
    /// The step of a quantity.
    /// </summary>
    /// <example>1</example>
    [NotMoney]
    public long Step { get; set; }

    /// <summary>
    /// The value chosen by default.
    /// </summary>
    /// <example>1</example>
    [NotMoney]
    public long Default { get; set; }

    /// <summary>
    /// The price of one unit of a quantity, or of the yes of a toggle, in minor units.
    /// </summary>
    /// <example>1500000</example>
    public long UnitPrice { get; set; }

    /// <summary>
    /// The key of the quantity whose units multiply the price; null when the price is not multiplied.
    /// </summary>
    /// <example>assemblies_number_meetings</example>
    public string? PerUnitOf { get; set; }

    /// <summary>
    /// The key of the yes/no attribute a quantity greater than zero turns on.
    /// </summary>
    /// <example>assemblies_virtual_enable</example>
    public string? EnableKey { get; set; }

    /// <summary>
    /// Whether a toggle is always on.
    /// </summary>
    /// <example>true</example>
    public bool Required { get; set; }

    /// <summary>
    /// The tiers. In a volume component, each one applies from its <c>value</c> up to where the next one starts.
    /// </summary>
    public List<PackageTierDto> Tiers { get; set; } = [];

    /// <summary>
    /// In a volume component, how many units of the attribute each chosen unit delivers and charges; 1 in the others.
    /// </summary>
    /// <example>1</example>
    [NotMoney]
    public long Multiplier { get; set; } = 1;

    /// <summary>
    /// Whether what the component delivers is used up: extending it means buying more units, with no credit for time.
    /// </summary>
    /// <example>false</example>
    public bool Consumable { get; set; }

    /// <summary>
    /// El componente para la pantalla.
    /// </summary>
    /// <param name="component">El componente.</param>
    /// <returns>El DTO.</returns>
    public static PackageComponentDto From(PackageComponent component) => new()
    {
        Key = component.Key,
        Kind = component.Kind,
        Combine = component.Combination,
        Min = component.Min,
        Max = component.Max,
        Step = component.Step,
        Default = component.Default,
        UnitPrice = component.UnitPrice.Amount,
        PerUnitOf = component.PerUnitOf,
        EnableKey = component.EnableKey,
        Required = component.Required,
        Tiers = [.. (component.Tiers ?? []).Select(x => new PackageTierDto { Value = x.Value, Price = x.Price.Amount })],
        Multiplier = component.Multiplier ?? 1,
        Consumable = component.Consumable == true
    };
}

/// <summary>
/// A tier of a component.
/// </summary>
public class PackageTierDto
{
    /// <summary>
    /// The value of the tier; in a volume component, the quantity from which it applies.
    /// </summary>
    /// <example>200</example>
    public long Value { get; set; }

    /// <summary>
    /// The price of the tier, in minor units; in a volume component, the price of each unit delivered.
    /// </summary>
    /// <example>88000000</example>
    public long Price { get; set; }
}

/// <summary>
/// A price with its tax, in minor units.
/// </summary>
public class PackagePriceDto
{
    /// <summary>
    /// The price before tax.
    /// </summary>
    /// <example>199000000</example>
    public long SubTotal { get; set; }

    /// <summary>
    /// The tax.
    /// </summary>
    /// <example>37810000</example>
    public long Tax { get; set; }

    /// <summary>
    /// The price, tax included.
    /// </summary>
    /// <example>236810000</example>
    public long Total { get; set; }
}
