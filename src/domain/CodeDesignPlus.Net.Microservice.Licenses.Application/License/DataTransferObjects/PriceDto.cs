using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.License.DataTransferObjects;

/// <summary>
/// A price of a license. Amounts are in minor units of the currency (cents: 12000000 is $120.000,00 COP) and rates in basis points (1900 is 19 %). The server computes the totals, so every client shows the same figures.
/// </summary>
public class PriceDto
{
    /// <summary>
    /// How often the price is charged.
    /// </summary>
    /// <example>Monthly</example>
    public BillingType BillingType { get; set; }
    /// <summary>
    /// What the price is charged for.
    /// </summary>
    /// <example>FlatRate</example>
    public BillingModel BillingModel { get; set; }

    /// <summary>
    /// The price before discount and tax, in minor units.
    /// </summary>
    /// <example>29000000</example>
    public long BasePrice { get; set; }

    /// <summary>
    /// The ISO 4217 currency of every amount of the price.
    /// </summary>
    /// <example>COP</example>
    public string Currency { get; set; } = string.Empty;

    /// <summary>
    /// The discount rate, in basis points.
    /// </summary>
    /// <example>0</example>
    public int DiscountBasisPoints { get; set; }

    /// <summary>
    /// The tax rate, in basis points; zero unless the price is taxed.
    /// </summary>
    /// <example>1900</example>
    public int TaxBasisPoints { get; set; }

    /// <summary>
    /// Whether the price is taxed, excluded or exempt.
    /// </summary>
    /// <example>Taxed</example>
    public TaxTreatment TaxTreatment { get; set; }

    /// <summary>
    /// The legal basis of an excluded or exempt price; null when the price is taxed.
    /// </summary>
    public string? TaxLegalBasis { get; set; }

    /// <summary>
    /// The discount, in minor units.
    /// </summary>
    /// <example>0</example>
    public long Discount { get; set; }

    /// <summary>
    /// The price after the discount and before tax, in minor units.
    /// </summary>
    /// <example>29000000</example>
    public long SubTotal { get; set; }

    /// <summary>
    /// The tax, in minor units.
    /// </summary>
    /// <example>5510000</example>
    public long Tax { get; set; }

    /// <summary>
    /// What the buyer pays: the subtotal plus the tax, in minor units.
    /// </summary>
    /// <example>34510000</example>
    public long Total { get; set; }

    /// <summary>
    /// Projects a domain <see cref="Price"/> into its read contract, carrying the amounts in minor units
    /// and resolving the totals server-side.
    /// </summary>
    /// <param name="price">The domain value object to project.</param>
    /// <returns>A new <see cref="PriceDto"/>.</returns>
    public static PriceDto FromDomain(Price price)
    {
        return new PriceDto
        {
            BillingType = price.BillingType,
            BillingModel = price.BillingModel,
            BasePrice = price.BasePrice.Amount,
            Currency = price.BasePrice.Currency,
            DiscountBasisPoints = price.DiscountBasisPoints,
            TaxBasisPoints = price.TaxBasisPoints,
            TaxTreatment = price.TaxTreatment,
            TaxLegalBasis = price.TaxLegalBasis,
            Discount = price.Discount.Amount,
            SubTotal = price.SubTotal.Amount,
            Tax = price.Tax.Amount,
            Total = price.Total.Amount
        };
    }
}
