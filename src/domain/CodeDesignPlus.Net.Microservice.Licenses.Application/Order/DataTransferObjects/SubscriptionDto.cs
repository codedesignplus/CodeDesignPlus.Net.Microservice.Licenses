using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.Order.DataTransferObjects;

/// <summary>
/// The subscription of a residential complex: its current license, until when it is paid and where it stands in its validity. Amounts are in minor units of <c>currency</c>.
/// </summary>
public class SubscriptionDto
{
    /// <summary>
    /// The current order.
    /// </summary>
    /// <example>c4f2a8e1-7b3d-4a9c-8e5f-2b6d1a0c9e73</example>
    public required Guid Id { get; set; }

    /// <summary>
    /// The license of the current order, as it was bought.
    /// </summary>
    public SubscriptionLicenseDto License { get; set; } = null!;

    /// <summary>
    /// The status of the payment of the current order.
    /// </summary>
    /// <example>Succeeded</example>
    public PaymentStatus PaymentStatus { get; set; }

    /// <summary>
    /// The status of the setup of the current order.
    /// </summary>
    /// <example>Completed</example>
    public ProvisioningStatus ProvisioningStatus { get; set; }

    /// <summary>
    /// When the current order was made.
    /// </summary>
    /// <example>2026-11-20T14:05:12Z</example>
    public Instant CreatedAt { get; set; }

    /// <summary>
    /// Whether the current order is active.
    /// </summary>
    /// <example>true</example>
    public bool IsActive { get; set; }

    /// <summary>
    /// The start of the current period.
    /// </summary>
    /// <example>2026-11-20T14:07:40Z</example>
    public Instant PeriodStart { get; set; }

    /// <summary>
    /// Until when the subscription is paid: the end of the current period or, when a renewal is already paid, the end of that one.
    /// </summary>
    /// <example>2027-11-20T14:07:40Z</example>
    public Instant PeriodEnd { get; set; }

    /// <summary>
    /// The calendar days left until <c>periodEnd</c> in the time zone of the residential complex: zero on the day it expires, negative afterwards.
    /// </summary>
    /// <example>350</example>
    public int DaysRemaining { get; set; }

    /// <summary>
    /// Where the subscription stands: <c>Active</c>, <c>Expiring</c>, <c>Grace</c> or <c>Expired</c>.
    /// </summary>
    /// <example>Active</example>
    public SubscriptionStatus Status { get; set; }

    /// <summary>
    /// When the grace period after the expiration ends. After it, the platform is read-only until the renewal is paid.
    /// </summary>
    /// <example>2027-12-05T14:07:40Z</example>
    public Instant GraceEndsAt { get; set; }

    /// <summary>
    /// The credit balance of the residential complex.
    /// </summary>
    /// <example>0</example>
    public long CreditBalance { get; set; }

    /// <summary>
    /// The ISO 4217 currency of the amounts.
    /// </summary>
    /// <example>COP</example>
    public string Currency { get; set; } = string.Empty;

    /// <summary>
    /// How often the current license is billed: what each renewal lasts.
    /// </summary>
    /// <example>Annually</example>
    public BillingType BillingType { get; set; }

    /// <summary>
    /// Whether a renewal or a change of license is waiting for its payment.
    /// </summary>
    /// <example>false</example>
    public bool HasPaymentInProgress { get; set; }

    /// <summary>
    /// The add-on packages in force and the paid ones that start later; <c>isActive</c> says whether each one counts today.
    /// </summary>
    public List<Package.DataTransferObjects.PackageLineDto> Packages { get; set; } = [];

    /// <summary>
    /// The limits in force today: those of the license combined with those of the packages that count.
    /// </summary>
    /// <example>{"assemblies_virtual_enable":"true","assemblies_number_meetings":"3","assemblies_max_participants":"100"}</example>
    public Dictionary<string, string> EffectiveAttributes { get; set; } = [];
}
