namespace CodeDesignPlus.Net.Microservice.Licenses.Application.License.Commands.DeleteLicense;

/// <summary>
/// Deletes a license: it is no longer sold. Subscriptions that already have it keep it until their period ends.
/// </summary>
/// <param name="Id">The identifier of the license. <example>7a1c0e52-4b3d-4f6a-9c1e-2d5b8f3a6e01</example></param>
[DtoGenerator]
public record DeleteLicenseCommand(Guid Id) : ICommand;

public class Validator : AbstractValidator<DeleteLicenseCommand>
{
    public Validator()
    {
        RuleFor(x => x.Id).NotEmpty().NotNull();
    }
}
