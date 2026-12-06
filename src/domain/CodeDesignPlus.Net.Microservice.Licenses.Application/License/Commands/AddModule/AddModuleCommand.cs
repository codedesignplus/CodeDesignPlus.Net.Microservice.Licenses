namespace CodeDesignPlus.Net.Microservice.Licenses.Application.License.Commands.AddModule;

/// <summary>
/// Adds a module to a license.
/// </summary>
/// <param name="Id">The identifier of the license. Taken from the route; the value in the body is ignored. <example>7a1c0e52-4b3d-4f6a-9c1e-2d5b8f3a6e01</example></param>
/// <param name="IdModule">The identifier of the module in the module catalog. <example>5d2f8a90-1c3e-4b7a-8e6f-0a9b2c4d6e81</example></param>
/// <param name="Name">The name of the module (up to 100 characters). <example>Zonas comunes</example></param>
/// <param name="Description">What the module does. <example>Bookings of the gym, the party room and the barbecue area, with their rules and fees.</example></param>
[DtoGenerator]
public record AddModuleCommand(Guid Id, Guid IdModule, string Name, string Description) : ICommand;

public class Validator : AbstractValidator<AddModuleCommand>
{
    public Validator()
    {
        RuleFor(x => x.IdModule).NotEmpty().NotNull();
        RuleFor(x => x.Name).NotEmpty().NotNull().MaximumLength(FieldLength.Name);
        RuleFor(x => x.Description).NotEmpty().NotNull();
    }
}
