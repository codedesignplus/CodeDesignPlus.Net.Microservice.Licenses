using CodeDesignPlus.Net.Microservice.Licenses.Application.License.DataTransferObjects;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.License.Commands.UpdateLicense;

/// <summary>
/// Replaces the data of a license. Subscriptions already paid keep the copy they bought.
/// </summary>
/// <param name="Id">The identifier of the license. Taken from the route; the value in the body is ignored. <example>7a1c0e52-4b3d-4f6a-9c1e-2d5b8f3a6e01</example></param>
/// <param name="Name">The name of the license, as the pricing page shows it (up to 100 characters). <example>Estándar</example></param>
/// <param name="ShortDescription">The one-line pitch of the pricing card (up to 100 characters). <example>Ideal for residential complexes that manage common areas, parking and visitors.</example></param>
/// <param name="Description">What the license includes, in a paragraph (up to 500 characters). <example>Everything in Esencial plus common area bookings, parking, storage rooms, vehicles, move-ins and the front desk.</example></param>
/// <param name="Modules">The modules the license unlocks. The license keeps a copy: renaming a module later does not change it.</param>
/// <param name="Prices">The prices of the license, one per billing period (monthly, annual). At least one.</param>
/// <param name="Icon">The icon of the pricing card: an Iconify name and a hexadecimal color.</param>
/// <param name="TermsOfService">The terms of service the buyer accepts, in Markdown (up to 20,480 characters). <example>1. The service is provided as software in the cloud...</example></param>
/// <param name="Attributes">Limits and features of the license, as text by key; the screens show them on the pricing card. <example>{"Ideal para":"Conjuntos de 50 a 300 unidades","Soporte":"Correo y chat en horario hábil"}</example></param>
/// <param name="IsActive">Whether the license can be bought. An inactive license stays on the subscriptions that already have it. <example>true</example></param>
/// <param name="IsPopular">Whether the pricing page highlights the license as the recommended one. <example>false</example></param>
/// <param name="ShowInLandingPage">Whether the license is public. A private license is only offered to the tenants listed in <c>offeredTo</c>. <example>true</example></param>
/// <param name="InvoiceConcept">The concept the electronic invoice of the license carries (up to 200 characters). <example>Suscripción al servicio en la nube Kappali (SaaS), licencia Estándar</example></param>
/// <param name="OfferedTo">For a private license, the tenants it is offered to. Ignored for a public one.</param>
[DtoGenerator]
public record UpdateLicenseCommand(Guid Id, string Name, string ShortDescription, string Description, List<ModuleDto> Modules, List<PriceInput> Prices, Icon Icon, string TermsOfService, Dictionary<string, string> Attributes, bool IsActive, bool IsPopular, bool ShowInLandingPage, string InvoiceConcept, List<OfferedTenant>? OfferedTo) : ICommand;

public class Validator : AbstractValidator<UpdateLicenseCommand>
{
    public Validator()
    {
        RuleFor(x => x.Id).NotEmpty().NotNull();
        RuleFor(x => x.Name).NotEmpty().NotNull().MaximumLength(FieldLength.Name);
        RuleFor(x => x.Description).NotEmpty().NotNull().MaximumLength(FieldLength.Description);
        RuleFor(x => x.Prices).NotNull().NotEmpty();
        RuleFor(x => x.Icon).NotNull();
        RuleFor(x => x.TermsOfService).NotEmpty().NotNull().MaximumLength(20480);
        RuleFor(x => x.ShortDescription).NotEmpty().NotNull().MaximumLength(100);
        RuleFor(x => x.InvoiceConcept).NotEmpty().MaximumLength(FieldLength.Title);
        RuleForEach(x => x.Prices).ChildRules(price =>
        {
            price.RuleFor(x => x.TaxTreatment).IsInEnum();
            price.RuleFor(x => x.TaxLegalBasis).MaximumLength(FieldLength.Title);
        });
        RuleForEach(x => x.OfferedTo).ChildRules(tenant =>
        {
            tenant.RuleFor(x => x.TenantId).NotEmpty();
            tenant.RuleFor(x => x.TenantName).NotEmpty().MaximumLength(FieldLength.Name);
        });
    }
}
