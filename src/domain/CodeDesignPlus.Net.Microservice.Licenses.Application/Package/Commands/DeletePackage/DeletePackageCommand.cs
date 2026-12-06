namespace CodeDesignPlus.Net.Microservice.Licenses.Application.Package.Commands.DeletePackage;

/// <summary>
/// Deletes an add-on package: it is no longer sold nor renewed. What was already bought lasts until its end.
/// </summary>
/// <param name="Id">The identifier of the package. <example>7390a001-0000-4000-8000-000000000001</example></param>
[DtoGenerator]
public record DeletePackageCommand(Guid Id) : ICommand;

/// <summary>
/// Valida el comando.
/// </summary>
public class Validator : AbstractValidator<DeletePackageCommand>
{
    /// <summary>
    /// Crea el validador.
    /// </summary>
    public Validator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
