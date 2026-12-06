using CodeDesignPlus.Net.Microservice.Licenses.Domain.Entities;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.License.DataTransferObjects;

/// <summary>
/// A license of the catalog: the plan a residential complex subscribes to, with its modules, prices and terms.
/// </summary>
public class LicenseDto : IDtoBase
{

    /// <summary>
    /// The identifier of the license.
    /// </summary>
    /// <example>7a1c0e52-4b3d-4f6a-9c1e-2d5b8f3a6e01</example>
    public Guid Id { get; set; }

    /// <summary>
    /// The name of the license.
    /// </summary>
    /// <example>Estándar</example>
    public string Name { get; set; } = null!;

    /// <summary>
    /// What the license includes.
    /// </summary>
    /// <example>Everything in Esencial plus common area bookings, parking, storage rooms, vehicles, move-ins and the front desk.</example>
    public string Description { get; set; } = null!;

    /// <summary>
    /// The one-line pitch of the pricing card.
    /// </summary>
    /// <example>Ideal for residential complexes that manage common areas, parking and visitors.</example>
    public string ShortDescription { get; set; } = null!;

    /// <summary>
    /// Whether the pricing page highlights the license as the recommended one.
    /// </summary>
    /// <example>false</example>
    public bool IsPopular { get; set; } = false;

    /// <summary>
    /// The modules the license unlocks.
    /// </summary>
    public List<ModuleDto> Modules { get; set; } = [];

    /// <summary>
    /// The prices of the license, one per billing period.
    /// </summary>
    public List<PriceDto> Prices { get; set; } = [];

    /// <summary>
    /// Limits and features of the license, as text by key.
    /// </summary>
    /// <example>{"Ideal para":"Conjuntos de 50 a 300 unidades","Soporte":"Correo y chat en horario hábil"}</example>
    public Dictionary<string, string> Attributes { get; set; } = [];

    /// <summary>
    /// The icon of the pricing card.
    /// </summary>
    public Icon Icon { get; set; } = null!;

    /// <summary>
    /// The terms of service the buyer accepts, in Markdown.
    /// </summary>
    /// <example>1. The service is provided as software in the cloud...</example>
    public string TermsOfService { get; set; } = null!;

    /// <summary>
    /// Whether the license is public. A private license is only offered to the tenants in <c>offeredTo</c>.
    /// </summary>
    /// <example>true</example>
    public bool ShowInLandingPage { get; set; } = false;

    /// <summary>
    /// Whether the license can be bought.
    /// </summary>
    /// <example>true</example>
    public bool IsActive { get; set; } = false;

    /// <summary>
    /// The concept the electronic invoice of the license carries.
    /// </summary>
    /// <example>Suscripción al servicio en la nube Kappali (SaaS), licencia Estándar</example>
    public string? InvoiceConcept { get; set; }

    /// <summary>
    /// For a private license, the tenants it is offered to.
    /// </summary>
    public List<LicenseOfferDto> OfferedTo { get; set; } = [];
}

/// <summary>
/// A tenant a private license or package is offered to.
/// </summary>
public class LicenseOfferDto
{
    /// <summary>
    /// The identifier of the tenant (the residential complex).
    /// </summary>
    /// <example>9b3e7c1a-2f4d-4e8b-a6c5-1d0f3e7a9b24</example>
    public Guid TenantId { get; set; }

    /// <summary>
    /// The name of the tenant when the offer was made.
    /// </summary>
    /// <example>Conjunto Residencial Los Almendros</example>
    public string TenantName { get; set; } = string.Empty;

    /// <summary>
    /// The user who made the offer.
    /// </summary>
    /// <example>1e4a7d2c-6b9f-4c3e-8a1d-5f2b7e9c0d36</example>
    public Guid OfferedBy { get; set; }

    /// <summary>
    /// When the offer was made.
    /// </summary>
    /// <example>2026-11-18T15:30:00Z</example>
    public Instant OfferedAt { get; set; }

    /// <summary>
    /// Whether the tenant already has the license, paid and active. Its offer cannot be withdrawn. Filled only in the platform view.
    /// </summary>
    /// <example>false</example>
    public bool Taken { get; set; }

    /// <summary>
    /// Whether the tenant has a change to this license waiting for its payment. Its offer cannot be withdrawn until the payment ends. Filled only in the platform view.
    /// </summary>
    /// <example>false</example>
    public bool PaymentInProgress { get; set; }
}