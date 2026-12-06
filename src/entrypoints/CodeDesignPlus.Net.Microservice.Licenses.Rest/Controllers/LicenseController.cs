using System.ComponentModel;
using Microsoft.AspNetCore.Authorization;
using CodeDesignPlus.Net.Core.Abstractions.Models.Pager;
using CodeDesignPlus.Net.Microservice.Licenses.Application.License.DataTransferObjects;

namespace CodeDesignPlus.Net.Microservice.Licenses.Rest.Controllers;

/// <summary>
/// Licenses: the plans a residential complex subscribes to (Esencial, Estándar, Élite), with the modules they unlock,
/// their prices and their terms of service.
/// </summary>
/// <remarks>
/// The public catalog needs no token; the platform view and every change need one.
/// </remarks>
/// <param name="mediator">Mediator instance for sending commands and queries.</param>
/// <param name="mapper">Mapper instance for mapping between DTOs and commands/queries.</param>
[Route("api/[controller]")]
[ApiController]
[Description("Licencias")]
public class LicenseController(IMediator mediator, IMapper mapper) : ControllerBase
{
    /// <summary>
    /// Lists the public licenses
    /// </summary>
    /// <remarks>
    /// The catalog of the pricing page and the checkout: active licenses visible to everyone. Private licenses are not listed.
    /// Filter, sort and page with the query parameters. For example, by name: <c>orderBy=name</c>.
    /// </remarks>
    /// <param name="criteria">Filters, order and paging.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A page of public licenses.</returns>
    [HttpGet]
    [Description("Consultar las licencias públicas")]
    [AllowAnonymous]
    [ProducesResponseType<Pagination<LicenseDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLicenses([FromQuery] C.Criteria criteria, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetAllLicenseQuery(criteria, ForSaleOnly: true), cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Lists every license
    /// </summary>
    /// <remarks>
    /// The platform view: public and private licenses, active or not, with the tenants each private one is offered to.
    /// </remarks>
    /// <param name="criteria">Filters, order and paging.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A page of licenses.</returns>
    [HttpGet("all")]
    [Description("Consultar todas las licencias")]
    [ProducesResponseType<Pagination<LicenseDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllLicenses([FromQuery] C.Criteria criteria, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetAllLicenseQuery(criteria, ForSaleOnly: false), cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Gets a public license
    /// </summary>
    /// <remarks>
    /// A private license answers as not found.
    /// </remarks>
    /// <param name="id">The identifier of the license.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The license.</returns>
    [HttpGet("{id}")]
    [Description("Consultar una licencia pública por id")]
    [AllowAnonymous]
    [ProducesResponseType<LicenseDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLicenseById(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetLicenseByIdQuery(id, ForSaleOnly: true), cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Gets any license
    /// </summary>
    /// <remarks>
    /// The platform view: the license whether it is public or private.
    /// </remarks>
    /// <param name="id">The identifier of the license.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The license.</returns>
    [HttpGet("all/{id}")]
    [Description("Consultar cualquier licencia por id")]
    [ProducesResponseType<LicenseDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAnyLicenseById(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetLicenseByIdQuery(id, ForSaleOnly: false), cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Creates a license
    /// </summary>
    /// <remarks>
    /// Prices are written in major units of the currency and rates as percentages: a monthly price of $120.000 COP with
    /// 19 % VAT is <c>basePrice.amount=120000</c>, <c>basePrice.currency=COP</c> and <c>taxPercentage=19</c>.
    /// The client generates the identifier, so the request can be sent again safely after a network failure.
    /// </remarks>
    /// <param name="data">The license.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The license was created.</returns>
    [HttpPost]
    [Description("Crear una licencia")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CreateLicense([FromBody] CreateLicenseDto data, CancellationToken cancellationToken)
    {
        await mediator.Send(mapper.Map<CreateLicenseCommand>(data), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Adds a module to a license
    /// </summary>
    /// <param name="id">The identifier of the license.</param>
    /// <param name="data">The module.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The module was added.</returns>
    [HttpPost("{id}/module")]
    [Description("Agregar un módulo a una licencia")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AddModules(Guid id, [FromBody] AddModuleDto data, CancellationToken cancellationToken)
    {
        data.Id = id;

        await mediator.Send(mapper.Map<AddModuleCommand>(data), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Updates a license
    /// </summary>
    /// <remarks>
    /// Subscriptions already paid keep the copy of the license they bought; the change applies to new purchases and renewals.
    /// A private license cannot stop being offered to a tenant that already has it or is paying a change to it.
    /// </remarks>
    /// <param name="id">The identifier of the license.</param>
    /// <param name="data">The new data of the license.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The license was updated.</returns>
    [HttpPut("{id}")]
    [Description("Actualizar una licencia")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateLicense(Guid id, [FromBody] UpdateLicenseDto data, CancellationToken cancellationToken)
    {
        data.Id = id;

        await mediator.Send(mapper.Map<UpdateLicenseCommand>(data), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Deletes a license
    /// </summary>
    /// <remarks>
    /// The license is no longer sold. Subscriptions that already have it keep it until their period ends.
    /// </remarks>
    /// <param name="id">The identifier of the license.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The license was deleted.</returns>
    [HttpDelete("{id}")]
    [Description("Eliminar una licencia")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteLicense(Guid id, CancellationToken cancellationToken)
    {
        await mediator.Send(new DeleteLicenseCommand(id), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Removes a module from a license
    /// </summary>
    /// <param name="id">The identifier of the license.</param>
    /// <param name="idModule">The identifier of the module.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The module was removed.</returns>
    [HttpDelete("{id}/module/{idModule}")]
    [Description("Quitar un módulo de una licencia")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveModule(Guid id, Guid idModule, CancellationToken cancellationToken)
    {
        await mediator.Send(new RemoveModuleCommand(id, idModule), cancellationToken);

        return NoContent();
    }
}