using CodeDesignPlus.Net.Microservice.Licenses.Application.Package.DataTransferObjects;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.Package.Commands.UpdatePackage;

/// <summary>
/// Replaces the data of an add-on package. What was already bought does not change: each order keeps its copy.
/// </summary>
/// <param name="Id">The identifier of the package. Taken from the route; the value in the body is ignored. <example>7390a001-0000-4000-8000-000000000001</example></param>
/// <param name="Name">The name of the package (up to 100 characters). <example>Virtual Básico</example></param>
/// <param name="ShortDescription">The one-line pitch of the package. <example>Virtual room for 3 assemblies, 12 council meetings and 4 committee meetings a year, with recording of the assemblies.</example></param>
/// <param name="Description">What the package includes and how long it lasts. <example>Virtual meeting room for the residential complex for 12 months from the purchase; with an annual license, it ends together with the license.</example></param>
/// <param name="Icon">The icon of the package: an Iconify name and a hexadecimal color.</param>
/// <param name="IsActive">Whether the package can be bought. <example>true</example></param>
/// <param name="IsPopular">Whether the screens highlight the package. <example>false</example></param>
/// <param name="ShowInLandingPage">Whether the package is public. A private package is only offered to the tenants in <c>offeredTo</c>. <example>true</example></param>
/// <param name="OfferedTo">For a private package, the tenants it is offered to. Ignored for a public one.</param>
/// <param name="Kind"><c>Fixed</c>: a closed set of attributes at one price. <c>Configurable</c>: the buyer chooses the value of each component and the price follows. <example>Fixed</example></param>
/// <param name="Currency">The ISO 4217 currency of every price of the package. <example>COP</example></param>
/// <param name="BasePrice">The price of a fixed package, or the starting price of a configurable one, in major units, before tax. <example>1990000</example></param>
/// <param name="MinimumPrice">The lowest price a configurable package is sold for, in major units, before tax; zero for none. <example>0</example></param>
/// <param name="TaxTreatment">Whether the package is <c>Taxed</c>, <c>Excluded</c> or <c>Exempt</c>. <example>Taxed</example></param>
/// <param name="TaxPercentage">The tax rate, as a percentage; zero unless the package is taxed. <example>19</example></param>
/// <param name="TaxLegalBasis">The legal basis of an excluded or exempt package; empty when it is taxed.</param>
/// <param name="InvoiceConcept">The concept the electronic invoice of the package carries (up to 200 characters). <example>Sala virtual de reuniones Kappali (SaaS), paquete Virtual Básico</example></param>
/// <param name="Attributes">The attributes a fixed package adds to the license. Empty for a configurable one.</param>
/// <param name="Components">The components the buyer chooses in a configurable package. Empty for a fixed one.</param>
[DtoGenerator]
public record UpdatePackageCommand(Guid Id, string Name, string ShortDescription, string Description, Icon Icon, bool IsActive, bool IsPopular, bool ShowInLandingPage, List<OfferedTenant>? OfferedTo, PackageKind Kind, string Currency, decimal BasePrice, decimal MinimumPrice, TaxTreatment TaxTreatment, decimal TaxPercentage, string? TaxLegalBasis, string InvoiceConcept, List<PackageAttributeInput>? Attributes, List<PackageComponentInput>? Components) : ICommand;

/// <summary>
/// Valida el comando.
/// </summary>
public class Validator : AbstractValidator<UpdatePackageCommand>
{
    /// <summary>
    /// Crea el validador.
    /// </summary>
    public Validator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(FieldLength.Name);
        RuleFor(x => x.ShortDescription).NotEmpty().MaximumLength(FieldLength.Title);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(FieldLength.Description);
        RuleFor(x => x.Icon).NotNull();
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.Currency).NotEmpty().Length(3);
        RuleFor(x => x.TaxTreatment).IsInEnum();
        RuleFor(x => x.TaxLegalBasis).MaximumLength(FieldLength.Title);
        RuleFor(x => x.InvoiceConcept).NotEmpty().MaximumLength(FieldLength.Title);
        RuleForEach(x => x.Attributes).ChildRules(attribute =>
        {
            attribute.RuleFor(x => x.Key).NotEmpty().MaximumLength(FieldLength.Name);
            attribute.RuleFor(x => x.Value).NotEmpty().MaximumLength(FieldLength.Name);
            attribute.RuleFor(x => x.Combine).IsInEnum();
        });
        RuleForEach(x => x.Components).ChildRules(component =>
        {
            component.RuleFor(x => x.Key).NotEmpty().MaximumLength(FieldLength.Name);
            component.RuleFor(x => x.Kind).IsInEnum();
            component.RuleFor(x => x.Combine).IsInEnum();
            component.RuleFor(x => x.PerUnitOf).MaximumLength(FieldLength.Name);
            component.RuleFor(x => x.EnableKey).MaximumLength(FieldLength.Name);
        });
        RuleForEach(x => x.OfferedTo).ChildRules(tenant =>
        {
            tenant.RuleFor(x => x.TenantId).NotEmpty();
            tenant.RuleFor(x => x.TenantName).NotEmpty().MaximumLength(FieldLength.Name);
        });
    }
}
