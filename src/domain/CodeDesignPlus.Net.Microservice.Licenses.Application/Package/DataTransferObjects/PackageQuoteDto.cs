using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ServiceDomain;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects;
using CodeDesignPlus.Net.Core.Abstractions.Attributes;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.Package.DataTransferObjects;

/// <summary>
/// The quote of an add-on package, always computed by the server. Amounts are in minor units of <c>currency</c>.
/// </summary>
public class PackageQuoteDto
{
    /// <summary>
    /// The identifier of the package.
    /// </summary>
    /// <example>7390a001-0000-4000-8000-000000000001</example>
    public Guid PackageId { get; set; }

    /// <summary>
    /// The name of the package.
    /// </summary>
    /// <example>Virtual Básico</example>
    public string Name { get; set; } = string.Empty;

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
    /// The values chosen, completed with the defaults.
    /// </summary>
    /// <example>{}</example>
    public Dictionary<string, string> Selections { get; set; } = [];

    /// <summary>
    /// What each component adds to the price.
    /// </summary>
    public List<PackageQuoteLineDto> Lines { get; set; } = [];

    /// <summary>
    /// The price of a fixed package, or the starting price of a configurable one, before tax.
    /// </summary>
    /// <example>199000000</example>
    public long BasePrice { get; set; }

    /// <summary>
    /// Whether the minimum price of the package was charged.
    /// </summary>
    /// <example>false</example>
    public bool MinimumApplied { get; set; }

    /// <summary>
    /// The price before tax.
    /// </summary>
    /// <example>199000000</example>
    public long SubTotal { get; set; }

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
    /// The tax.
    /// </summary>
    /// <example>37810000</example>
    public long Tax { get; set; }

    /// <summary>
    /// The price, tax included.
    /// </summary>
    /// <example>236810000</example>
    public long Total { get; set; }

    /// <summary>
    /// The attributes the package adds to the license.
    /// </summary>
    public List<PackageAttributeDto> Attributes { get; set; } = [];

    /// <summary>
    /// When extending a package, the package line it replaces.
    /// </summary>
    public Guid? ReplacesLineId { get; set; }

    /// <summary>
    /// Whether it adds to a used-up package the residential complex already has: <c>lines</c> and the amounts are only what is added, with no credit; <c>selections</c> and <c>attributes</c> are the total it ends with.
    /// </summary>
    /// <example>false</example>
    public bool IsAddition { get; set; }

    /// <summary>
    /// When extending a package, the unused part of the line it replaces, tax included.
    /// </summary>
    /// <example>0</example>
    public long Credit { get; set; }

    /// <summary>
    /// The tax included in <c>credit</c>.
    /// </summary>
    /// <example>0</example>
    public long CreditTax { get; set; }

    /// <summary>
    /// The credit balance of the residential complex applied.
    /// </summary>
    /// <example>0</example>
    public long CreditBalanceApplied { get; set; }

    /// <summary>
    /// What the payment gateway charges.
    /// </summary>
    /// <example>236810000</example>
    public long AmountDue { get; set; }

    /// <summary>
    /// The credit balance left afterwards.
    /// </summary>
    /// <example>0</example>
    public long RemainingCreditBalance { get; set; }

    /// <summary>
    /// From when the package counts, when quoted for a residential complex; null without a session.
    /// </summary>
    /// <example>2026-12-05T15:00:00Z</example>
    public Instant? PeriodStart { get; set; }

    /// <summary>
    /// Until when the package counts, when quoted for a residential complex; null without a session.
    /// </summary>
    /// <example>2027-11-20T14:07:40Z</example>
    public Instant? PeriodEnd { get; set; }

    /// <summary>
    /// La cotización sin copropiedad: se cobra entera.
    /// </summary>
    /// <param name="quote">La cotización.</param>
    /// <returns>El DTO.</returns>
    public static PackageQuoteDto From(PackageQuote quote) => new()
    {
        PackageId = quote.Package.Id,
        Name = quote.Package.Name,
        Kind = quote.Package.Kind,
        Currency = quote.Total.Currency,
        Selections = new Dictionary<string, string>(quote.Selections),
        Lines = [.. quote.Lines.Select(x => new PackageQuoteLineDto { Key = x.Key, Value = x.Value, Units = x.Units, UnitPrice = x.UnitPrice.Amount, Amount = x.Amount.Amount })],
        BasePrice = quote.BasePrice.Amount,
        MinimumApplied = quote.MinimumApplied,
        SubTotal = quote.SubTotal.Amount,
        TaxTreatment = quote.Package.TaxTreatment,
        TaxBasisPoints = quote.Package.TaxBasisPoints,
        Tax = quote.Tax.Amount,
        Total = quote.Total.Amount,
        Attributes = [.. quote.Attributes.Select(PackageAttributeDto.From)],
        IsAddition = quote.IsAddition,
        AmountDue = quote.Total.Amount
    };
}

/// <summary>
/// What a component adds to the price of a package.
/// </summary>
public class PackageQuoteLineDto
{
    /// <summary>
    /// The key of the component.
    /// </summary>
    /// <example>assemblies_max_participants</example>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// The value chosen.
    /// </summary>
    /// <example>200</example>
    public string Value { get; set; } = string.Empty;

    /// <summary>
    /// The units the price was multiplied by; when adding to a used-up package, only the units added.
    /// </summary>
    /// <example>3</example>
    [NotMoney]
    public long Units { get; set; }

    /// <summary>
    /// The price of one unit.
    /// </summary>
    /// <example>88000000</example>
    public long UnitPrice { get; set; }

    /// <summary>
    /// What the component adds to the price.
    /// </summary>
    /// <example>264000000</example>
    public long Amount { get; set; }
}

/// <summary>
/// An add-on package of an order or of a subscription. Amounts are in minor units of <c>currency</c>.
/// </summary>
public class PackageLineDto
{
    /// <summary>
    /// The identifier of the package line.
    /// </summary>
    /// <example>3c8e1f5a-0b7d-4a2e-9f6c-8d4b2a1e7c50</example>
    public Guid LineId { get; set; }

    /// <summary>
    /// The order that paid it.
    /// </summary>
    /// <example>e7b3d9a2-5c1f-4e8a-b2d6-9f0c4a7e1b35</example>
    public Guid? OrderId { get; set; }

    /// <summary>
    /// The identifier of the package in the catalog.
    /// </summary>
    /// <example>7390a001-0000-4000-8000-000000000001</example>
    public Guid PackageId { get; set; }

    /// <summary>
    /// The name of the package when it was bought.
    /// </summary>
    /// <example>Virtual Básico</example>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// <c>Fixed</c> or <c>Configurable</c>.
    /// </summary>
    /// <example>Fixed</example>
    public PackageKind Kind { get; set; }

    /// <summary>
    /// The values chosen.
    /// </summary>
    /// <example>{}</example>
    public Dictionary<string, string> Selections { get; set; } = [];

    /// <summary>
    /// The attributes it adds to the license.
    /// </summary>
    public List<PackageAttributeDto> Attributes { get; set; } = [];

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

    /// <summary>
    /// The ISO 4217 currency of the amounts.
    /// </summary>
    /// <example>COP</example>
    public string Currency { get; set; } = string.Empty;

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
    /// The concept the electronic invoice carries.
    /// </summary>
    /// <example>Sala virtual de reuniones Kappali (SaaS), paquete Virtual Básico</example>
    public string? InvoiceConcept { get; set; }

    /// <summary>
    /// The start of its period; null until it is paid.
    /// </summary>
    /// <example>2026-12-05T15:00:00Z</example>
    public Instant? PeriodStart { get; set; }

    /// <summary>
    /// The end of its period; null until it is paid.
    /// </summary>
    /// <example>2027-11-20T14:07:40Z</example>
    public Instant? PeriodEnd { get; set; }

    /// <summary>
    /// The package line it replaces, when it extends one.
    /// </summary>
    public Guid? ReplacesLineId { get; set; }

    /// <summary>
    /// Whether it counts today: the license is paid, the line is within its period and no other line replaces it.
    /// </summary>
    /// <example>true</example>
    public bool IsActive { get; set; }

    /// <summary>
    /// Whether the line was added to the one it replaces: its amounts are only what was added; its attributes, the total.
    /// </summary>
    /// <example>false</example>
    public bool IsAddition { get; set; }

    /// <summary>
    /// La línea para la pantalla.
    /// </summary>
    /// <param name="line">La línea.</param>
    /// <param name="orderId">La orden que la pagó.</param>
    /// <param name="isActive">Si cuenta hoy.</param>
    /// <returns>El DTO.</returns>
    public static PackageLineDto From(PackageLine line, Guid? orderId = null, bool isActive = false) => new()
    {
        LineId = line.LineId,
        OrderId = orderId,
        PackageId = line.PackageId,
        Name = line.Name,
        Kind = line.Kind,
        Selections = new Dictionary<string, string>(line.Selections ?? []),
        Attributes = [.. line.Attributes.Select(PackageAttributeDto.From)],
        SubTotal = line.SubTotal.Amount,
        Tax = line.Tax.Amount,
        Total = line.Total.Amount,
        Currency = line.Total.Currency,
        TaxTreatment = line.TaxTreatment,
        TaxBasisPoints = line.TaxBasisPoints,
        TaxLegalBasis = line.TaxLegalBasis,
        InvoiceConcept = line.InvoiceConcept,
        PeriodStart = line.PeriodStart,
        PeriodEnd = line.PeriodEnd,
        ReplacesLineId = line.ReplacesLineId,
        IsActive = isActive,
        IsAddition = line.AddsToReplaced == true
    };
}
