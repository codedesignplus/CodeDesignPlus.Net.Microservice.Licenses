using CodeDesignPlus.Net.Microservice.Licenses.Application.Package.DataTransferObjects;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.Subscriptions.DataTransferObjects;

/// <summary>
/// What renewing the license with its add-on packages costs. Amounts are in minor units of <c>currency</c>.
/// </summary>
public class RenewalQuoteDto
{
    /// <summary>
    /// The ISO 4217 currency of the amounts.
    /// </summary>
    /// <example>COP</example>
    public string Currency { get; set; } = string.Empty;

    /// <summary>
    /// How often the license is billed.
    /// </summary>
    /// <example>Annually</example>
    public BillingType BillingType { get; set; }

    /// <summary>
    /// The current price of the license.
    /// </summary>
    public PackagePriceDto License { get; set; } = new();

    /// <summary>
    /// The add-on packages renewed.
    /// </summary>
    public List<PackageQuoteDto> Packages { get; set; } = [];

    /// <summary>
    /// The full price: the license plus the packages, tax included.
    /// </summary>
    /// <example>593810000</example>
    public long Total { get; set; }

    /// <summary>
    /// The credit balance applied.
    /// </summary>
    /// <example>0</example>
    public long CreditBalanceApplied { get; set; }

    /// <summary>
    /// What the payment gateway charges.
    /// </summary>
    /// <example>593810000</example>
    public long AmountDue { get; set; }

    /// <summary>
    /// The credit balance left afterwards.
    /// </summary>
    /// <example>0</example>
    public long RemainingCreditBalance { get; set; }
}
