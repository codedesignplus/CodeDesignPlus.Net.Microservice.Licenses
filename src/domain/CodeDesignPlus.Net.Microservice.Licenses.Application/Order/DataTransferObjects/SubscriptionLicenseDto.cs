using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.Order.DataTransferObjects;

/// <summary>
/// The license of a subscription, as it was bought. Amounts are in minor units of the currency.
/// </summary>
public class SubscriptionLicenseDto
{
    /// <summary>
    /// The identifier of the license in the catalog.
    /// </summary>
    /// <example>7a1c0e52-4b3d-4f6a-9c1e-2d5b8f3a6e01</example>
    public Guid Id { get; set; }

    /// <summary>
    /// The name of the license when it was bought.
    /// </summary>
    /// <example>Estándar</example>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// What the license costs per period, tax included.
    /// </summary>
    /// <example>357000000</example>
    public long Total { get; set; }

    /// <summary>
    /// The tax of the license per period.
    /// </summary>
    /// <example>57000000</example>
    public long Tax { get; set; }

    /// <summary>
    /// The price of the license per period before tax.
    /// </summary>
    /// <example>300000000</example>
    public long SubTotal { get; set; }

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
    /// What the license is charged for.
    /// </summary>
    /// <example>FlatRate</example>
    public BillingModel BillingModel { get; set; }

    /// <summary>
    /// What the license includes.
    /// </summary>
    /// <example>Everything in Esencial plus common area bookings, parking, storage rooms, vehicles, move-ins and the front desk.</example>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The one-line pitch of the license.
    /// </summary>
    /// <example>Ideal for residential complexes that manage common areas, parking and visitors.</example>
    public string ShortDescription { get; set; } = string.Empty;

    /// <summary>
    /// The icon of the license.
    /// </summary>
    public Icon Icon { get; set; } = null!;

    /// <summary>
    /// The terms of service accepted with the license, in Markdown.
    /// </summary>
    /// <example>1. The service is provided as software in the cloud...</example>
    public string TermsOfService { get; set; } = string.Empty;

    /// <summary>
    /// Whether the license was the recommended one.
    /// </summary>
    /// <example>false</example>
    public bool IsPopular { get; set; }

    /// <summary>
    /// Whether the license is public.
    /// </summary>
    /// <example>true</example>
    public bool ShowInLandingPage { get; set; }

    /// <summary>
    /// Limits and features of the license, as text by key.
    /// </summary>
    /// <example>{"Ideal para":"Conjuntos de 50 a 300 unidades","Soporte":"Correo y chat en horario hábil"}</example>
    public Dictionary<string, string> Attributes { get; set; } = [];

    /// <summary>
    /// The modules of the license when it was bought.
    /// </summary>
    public List<LicenseModule> Modules { get; set; } = [];
}
