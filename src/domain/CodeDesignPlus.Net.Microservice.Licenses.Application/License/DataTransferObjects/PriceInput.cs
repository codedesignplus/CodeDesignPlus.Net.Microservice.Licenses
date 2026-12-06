using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects;
using CodeDesignPlus.Net.ValueObjects.Financial;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.License.DataTransferObjects;

/// <summary>
/// A price of a license, as it is written: the amount in major units of the currency and the rates as percentages.
/// </summary>
/// <param name="BillingType">How often the price is charged: <c>Monthly</c> or <c>Annually</c>. <example>Monthly</example></param>
/// <param name="BillingModel">What the price is charged for. Kappali sells its licenses at a flat rate. <example>FlatRate</example></param>
/// <param name="BasePrice">The price before discount and tax, in major units, with its ISO 4217 currency.</param>
/// <param name="DiscountPercentage">The discount, as a percentage of the base price. <example>15</example></param>
/// <param name="TaxPercentage">The tax rate, as a percentage; zero unless the price is taxed. In Colombia, the VAT rate. <example>19</example></param>
/// <param name="TaxTreatment">Whether the price is <c>Taxed</c>, <c>Excluded</c> or <c>Exempt</c>. Taxed when omitted. <example>Taxed</example></param>
/// <param name="TaxLegalBasis">The legal basis of an excluded or exempt price; empty when the price is taxed. <example>Estatuto Tributario, artículo 476</example></param>
public sealed record PriceInput(
    BillingType BillingType,
    BillingModel BillingModel,
    MoneyInput BasePrice,
    decimal DiscountPercentage,
    decimal TaxPercentage,
    TaxTreatment TaxTreatment = TaxTreatment.Taxed,
    string? TaxLegalBasis = null)
{
    /// <summary>
    /// Builds the domain price once the currency of <see cref="BasePrice"/> is resolved.
    /// </summary>
    /// <param name="decimalDigits">The decimal digits of the currency.</param>
    /// <returns>The domain price.</returns>
    public Price ToPrice(short decimalDigits)
    {
        return Price.Create(BillingType, BasePrice.ToMoney(decimalDigits), BillingModel, BasisPoints.FromPercentage(DiscountPercentage), TaxTreatment, BasisPoints.FromPercentage(TaxPercentage), TaxLegalBasis);
    }
}
