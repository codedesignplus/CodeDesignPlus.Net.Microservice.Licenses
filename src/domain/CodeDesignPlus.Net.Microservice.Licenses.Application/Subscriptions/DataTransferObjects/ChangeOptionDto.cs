using CodeDesignPlus.Net.Microservice.Licenses.Application.License.DataTransferObjects;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Package.DataTransferObjects;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.Subscriptions.DataTransferObjects;

/// <summary>
/// A license the residential complex can change to, with its quote. Amounts are in minor units of <c>currency</c>.
/// </summary>
/// <remarks>
/// <c>price</c> is the full price with tax: what is charged and what the invoice says. <c>creditApplied</c> and <c>creditBalanceApplied</c>
/// pay part of it in advance, and <c>total</c> is what is left to pay at the payment gateway. When the credit exceeds the price,
/// <c>total</c> is zero and the rest stays as credit balance (<c>remainingCreditBalance</c>).
/// </remarks>
public class ChangeOptionDto
{
    /// <summary>
    /// The identifier of the license in the catalog.
    /// </summary>
    /// <example>2f9d4b7e-8a1c-4d3f-a5e2-6c0b9d8e7f14</example>
    public Guid LicenseId { get; set; }

    /// <summary>
    /// The name of the license.
    /// </summary>
    /// <example>Élite</example>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The one-line pitch of the license.
    /// </summary>
    /// <example>Every module of Kappali, for large residential complexes and mixed-use buildings.</example>
    public string ShortDescription { get; set; } = string.Empty;

    /// <summary>
    /// What the license includes.
    /// </summary>
    /// <example>Everything in Estándar plus assemblies, the council, coexistence and the regulations.</example>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The icon of the license.
    /// </summary>
    public Icon Icon { get; set; } = null!;

    /// <summary>
    /// Whether it is the recommended license.
    /// </summary>
    /// <example>true</example>
    public bool IsPopular { get; set; }

    /// <summary>
    /// Whether it is a tailored license: private and offered to this residential complex.
    /// </summary>
    /// <example>false</example>
    public bool IsTailored { get; set; }

    /// <summary>
    /// How often it is billed: the same as the current license.
    /// </summary>
    /// <example>Annually</example>
    public BillingType BillingType { get; set; }

    /// <summary>
    /// The ISO 4217 currency of the amounts.
    /// </summary>
    /// <example>COP</example>
    public string Currency { get; set; } = string.Empty;

    /// <summary>
    /// The full price of the new period, tax included.
    /// </summary>
    /// <example>892500000</example>
    public long Price { get; set; }

    /// <summary>
    /// The price before tax.
    /// </summary>
    /// <example>750000000</example>
    public long PriceSubTotal { get; set; }

    /// <summary>
    /// The tax of the price.
    /// </summary>
    /// <example>142500000</example>
    public long PriceTax { get; set; }

    /// <summary>
    /// Whether the price is taxed, excluded or exempt.
    /// </summary>
    /// <example>Taxed</example>
    public TaxTreatment TaxTreatment { get; set; }

    /// <summary>
    /// The tax rate, in basis points; zero unless the price is taxed.
    /// </summary>
    /// <example>1900</example>
    public int TaxBasisPoints { get; set; }

    /// <summary>
    /// The legal basis of an excluded or exempt price; null when it is taxed.
    /// </summary>
    public string? TaxLegalBasis { get; set; }

    /// <summary>
    /// The credit for the part of the current license not yet used: the unused base plus the tax paid for it.
    /// </summary>
    /// <example>178989040</example>
    public long Credit { get; set; }

    /// <summary>
    /// The tax included in <c>credit</c>.
    /// </summary>
    /// <example>28578082</example>
    public long CreditTax { get; set; }

    /// <summary>
    /// The part of the credit that pays this price (the credit, up to the price).
    /// </summary>
    /// <example>178989040</example>
    public long CreditApplied { get; set; }

    /// <summary>
    /// The part of the credit balance that pays this price.
    /// </summary>
    /// <example>0</example>
    public long CreditBalanceApplied { get; set; }

    /// <summary>
    /// What is left to pay at the payment gateway; zero when the credit and the credit balance cover it.
    /// </summary>
    /// <example>713510960</example>
    public long Total { get; set; }

    /// <summary>
    /// The credit balance left after the change.
    /// </summary>
    /// <example>0</example>
    public long RemainingCreditBalance { get; set; }

    /// <summary>
    /// The detail of the credit: the unused part of each paid period.
    /// </summary>
    public List<CreditedPeriodDto> CreditDetail { get; set; } = [];

    /// <summary>
    /// The modules the residential complex gains.
    /// </summary>
    public List<ModuleDto> GainedModules { get; set; } = [];

    /// <summary>
    /// The attributes it gains or that go up, with the value of the new license.
    /// </summary>
    /// <example>{"Soporte":"Gerente de cuenta y soporte prioritario"}</example>
    public Dictionary<string, string> GainedAttributes { get; set; } = [];

    /// <summary>
    /// All the modules of the license.
    /// </summary>
    public List<ModuleDto> Modules { get; set; } = [];

    /// <summary>
    /// All the attributes of the license.
    /// </summary>
    /// <example>{"Ideal para":"Conjuntos de más de 300 unidades","Soporte":"Gerente de cuenta y soporte prioritario"}</example>
    public Dictionary<string, string> Attributes { get; set; } = [];

    /// <summary>
    /// With an annual license, the packages in force quoted again for the new period; empty with a monthly license, whose packages stay as they are.
    /// </summary>
    public List<PackageQuoteDto> Packages { get; set; } = [];

    /// <summary>
    /// The full price of those packages, tax included. <c>total</c> already includes it.
    /// </summary>
    /// <example>0</example>
    public long PackagesTotal { get; set; }
}

/// <summary>
/// The unused part of a paid period.
/// </summary>
public class CreditedPeriodDto
{
    /// <summary>
    /// The order of that period.
    /// </summary>
    /// <example>c4f2a8e1-7b3d-4a9c-8e5f-2b6d1a0c9e73</example>
    public Guid OrderId { get; set; }

    /// <summary>
    /// From when the period is no longer used.
    /// </summary>
    /// <example>2027-05-21T05:00:00Z</example>
    public Instant From { get; set; }

    /// <summary>
    /// The end of that period.
    /// </summary>
    /// <example>2027-11-20T14:07:40Z</example>
    public Instant To { get; set; }

    /// <summary>
    /// The days not used.
    /// </summary>
    /// <example>183</example>
    public int UnusedDays { get; set; }

    /// <summary>
    /// The days of the period.
    /// </summary>
    /// <example>365</example>
    public int PeriodDays { get; set; }

    /// <summary>
    /// The base invoiced for that period, before tax.
    /// </summary>
    /// <example>300000000</example>
    public long Base { get; set; }

    /// <summary>
    /// The base credited, before tax.
    /// </summary>
    /// <example>150410958</example>
    public long Amount { get; set; }

    /// <summary>
    /// The tax credited, at the rate of the invoice of that period.
    /// </summary>
    /// <example>28578082</example>
    public long Tax { get; set; }

    /// <summary>
    /// The tax rate of that invoice, in basis points; zero when it was not taxed.
    /// </summary>
    /// <example>1900</example>
    public int TaxBasisPoints { get; set; }

    /// <summary>
    /// What is credited: the base plus its tax.
    /// </summary>
    /// <example>178989040</example>
    public long Total { get; set; }

    /// <summary>
    /// The package line credited; null for the license.
    /// </summary>
    public Guid? LineId { get; set; }
}
