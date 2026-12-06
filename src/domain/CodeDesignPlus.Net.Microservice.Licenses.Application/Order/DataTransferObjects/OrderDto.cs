using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects;
using CodeDesignPlus.Net.ValueObjects.User;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.Order.DataTransferObjects;

/// <summary>
/// An order: the purchase, renewal or change of a license, or the purchase of an add-on package, with its payment and the setup of the residential complex. Amounts are in minor units of the currency.
/// </summary>
public class OrderDto : IDtoBase
{
    /// <summary>
    /// The identifier of the order.
    /// </summary>
    /// <example>c4f2a8e1-7b3d-4a9c-8e5f-2b6d1a0c9e73</example>
    public required Guid Id { get; set; }
    /// <summary>
    /// The identifier of its payment.
    /// </summary>
    /// <example>8e1b5c3a-9d2f-4a7e-b6c0-3f4a2d1e5b98</example>
    public Guid PaymentId { get; set; }
    /// <summary>
    /// Who bought.
    /// </summary>
    public Buyer Buyer { get; set; } = null!;
    /// <summary>
    /// The license as it was when the order was made: its price does not change if the catalog does.
    /// </summary>
    public Domain.ValueObjects.License License { get; set; } = null!;
    /// <summary>
    /// The residential complex of the order.
    /// </summary>
    public Tenant TenantDetail { get; set; } = null!;
    /// <summary>
    /// The status of the payment.
    /// </summary>
    /// <example>Succeeded</example>
    public PaymentStatus PaymentStatus { get; set; }
    /// <summary>
    /// The status of the setup of the residential complex after the payment.
    /// </summary>
    /// <example>Completed</example>
    public ProvisioningStatus ProvisioningStatus { get; set; }
    /// <summary>
    /// The steps of the setup, with their status.
    /// </summary>
    public List<Domain.ValueObjects.ProvisioningStep> ProvisioningHistory { get; set; } = [];

    /// <summary>
    /// The stored purchase receipt, once it exists. To download it, ask for a signed link with <c>GET /api/Order/{id}/receipt-url</c>.
    /// </summary>
    public Domain.ValueObjects.FileAttachment? Receipt { get; set; }
    /// <summary>
    /// When the order was made.
    /// </summary>
    /// <example>2026-11-20T14:05:12Z</example>
    public Instant CreatedAt { get; set; }
    /// <summary>
    /// Whether the order is active.
    /// </summary>
    /// <example>true</example>
    public bool IsActive { get; set; }

    /// <summary>
    /// What the order is for: <c>Purchase</c>, <c>Renewal</c>, <c>Change</c> or <c>Package</c>.
    /// </summary>
    /// <example>Purchase</example>
    public OrderType Type { get; set; }

    /// <summary>
    /// The start of the period the order pays; null until it is paid.
    /// </summary>
    /// <example>2026-11-20T14:07:40Z</example>
    public Instant? PeriodStart { get; set; }

    /// <summary>
    /// The end of the period the order pays; null until it is paid.
    /// </summary>
    /// <example>2027-11-20T14:07:40Z</example>
    public Instant? PeriodEnd { get; set; }

    /// <summary>
    /// In a change of license, the credit for the part of the previous license not yet used, tax included.
    /// </summary>
    /// <example>0</example>
    public long ProrationCredit { get; set; }

    /// <summary>
    /// The tax included in <c>prorationCredit</c>.
    /// </summary>
    /// <example>0</example>
    public long ProrationCreditTax { get; set; }

    /// <summary>
    /// The credit balance of the residential complex applied to the order.
    /// </summary>
    /// <example>0</example>
    public long CreditBalanceApplied { get; set; }

    /// <summary>
    /// What the payment gateway charges.
    /// </summary>
    /// <example>357000000</example>
    public long AmountDue { get; set; }

    /// <summary>
    /// The order that replaced this one before it was paid, if any.
    /// </summary>
    public Guid? SupersededBy { get; set; }

    /// <summary>
    /// The version of the terms of service accepted by whoever made the order.
    /// </summary>
    /// <example>2026-11-02</example>
    public string? AcceptedTermsVersion { get; set; }

    /// <summary>
    /// Why the payment was not approved; null when it was approved or there is no outcome yet.
    /// </summary>
    public PaymentFailureReason? FailureReason { get; set; }

    /// <summary>
    /// What the bank or the gateway said when it did not approve the payment, as it said it.
    /// </summary>
    public string? Error { get; set; }

    /// <summary>
    /// The add-on packages of the order.
    /// </summary>
    public List<Package.DataTransferObjects.PackageLineDto> Packages { get; set; } = [];

    /// <summary>
    /// The price of the order before tax: the license plus the packages.
    /// </summary>
    /// <example>300000000</example>
    public long SubTotal { get; set; }

    /// <summary>
    /// The tax of the order.
    /// </summary>
    /// <example>57000000</example>
    public long Tax { get; set; }

    /// <summary>
    /// The full price of the order, tax included. In a package order the license counts as zero.
    /// </summary>
    /// <example>357000000</example>
    public long Total { get; set; }
}