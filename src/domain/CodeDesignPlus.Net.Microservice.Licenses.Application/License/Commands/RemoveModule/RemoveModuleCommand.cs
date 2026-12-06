namespace CodeDesignPlus.Net.Microservice.Licenses.Application.License.Commands.RemoveModule;

/// <summary>
/// Removes a module from a license.
/// </summary>
/// <param name="Id">The identifier of the license. <example>7a1c0e52-4b3d-4f6a-9c1e-2d5b8f3a6e01</example></param>
/// <param name="IdModule">The identifier of the module. <example>5d2f8a90-1c3e-4b7a-8e6f-0a9b2c4d6e81</example></param>
[DtoGenerator]
public record RemoveModuleCommand(Guid Id, Guid IdModule) : ICommand;

public class Validator : AbstractValidator<RemoveModuleCommand>
{
    public Validator()
    {
        RuleFor(x => x.Id).NotEmpty().NotNull();
        RuleFor(x => x.IdModule).NotEmpty().NotNull();
    }
}
