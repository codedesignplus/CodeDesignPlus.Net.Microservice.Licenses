using System.ComponentModel;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Package.Commands.CreatePackage;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Package.Commands.DeletePackage;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Package.Commands.UpdatePackage;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Package.DataTransferObjects;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Package.Queries.GetAllPackages;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Package.Queries.GetAvailablePackages;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Package.Queries.GetPackageById;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Package.Queries.QuotePackage;
using Microsoft.AspNetCore.Authorization;
using CodeDesignPlus.Net.Core.Abstractions.Models.Pager;

namespace CodeDesignPlus.Net.Microservice.Licenses.Rest.Controllers;

/// <summary>
/// Add-on packages: extra features a residential complex buys on top of its license, such as a virtual room for its
/// assemblies and council meetings. A package is fixed (a closed set at one price) or configurable (the buyer chooses
/// each component and the price follows).
/// </summary>
/// <remarks>
/// The public catalog and the quote need no token; buying, the platform view and every change need one.
/// </remarks>
/// <param name="mediator">Mediator instance for sending commands and queries.</param>
/// <param name="mapper">Mapper instance for mapping between DTOs and commands.</param>
/// <param name="userContext">User context for the tenant of the session.</param>
[Route("api/[controller]")]
[ApiController]
[Description("Paquetes adicionales")]
public class PackageController(IMediator mediator, IMapper mapper, IUserContext userContext) : ControllerBase
{
    /// <summary>
    /// Lists the public packages
    /// </summary>
    /// <remarks>
    /// Active packages visible to everyone. Filter, sort and page with the query parameters.
    /// </remarks>
    /// <param name="criteria">Filters, order and paging.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A page of public packages.</returns>
    [HttpGet]
    [Description("Consultar los paquetes públicos")]
    [AllowAnonymous]
    [ProducesResponseType<Pagination<PackageDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPackages([FromQuery] C.Criteria criteria, CancellationToken cancellationToken)
    {
        return Ok(await mediator.Send(new GetAllPackagesQuery(criteria, ForSaleOnly: true), cancellationToken));
    }

    /// <summary>
    /// Lists every package
    /// </summary>
    /// <remarks>
    /// The platform view: public and private packages, active or not.
    /// </remarks>
    /// <param name="criteria">Filters, order and paging.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A page of packages.</returns>
    [HttpGet("all")]
    [Description("Consultar todos los paquetes")]
    [ProducesResponseType<Pagination<PackageDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllPackages([FromQuery] C.Criteria criteria, CancellationToken cancellationToken)
    {
        return Ok(await mediator.Send(new GetAllPackagesQuery(criteria, ForSaleOnly: false), cancellationToken));
    }

    /// <summary>
    /// Lists the packages the residential complex can buy
    /// </summary>
    /// <remarks>
    /// The public packages and the private ones offered to the residential complex of the session, cheapest first.
    /// </remarks>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The packages.</returns>
    [HttpGet("available")]
    [Description("Consultar los paquetes que puede comprar la copropiedad")]
    [ProducesResponseType<List<PackageDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAvailablePackages(CancellationToken cancellationToken)
    {
        return Ok(await mediator.Send(new GetAvailablePackagesQuery(userContext.Tenant), cancellationToken));
    }

    /// <summary>
    /// Gets a public package
    /// </summary>
    /// <remarks>
    /// A private package answers as not found.
    /// </remarks>
    /// <param name="id">The identifier of the package.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The package.</returns>
    [HttpGet("{id}")]
    [Description("Consultar un paquete público por id")]
    [AllowAnonymous]
    [ProducesResponseType<PackageDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPackageById(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await mediator.Send(new GetPackageByIdQuery(id, ForSaleOnly: true), cancellationToken));
    }

    /// <summary>
    /// Gets any package
    /// </summary>
    /// <remarks>
    /// The platform view: the package whether it is public or private.
    /// </remarks>
    /// <param name="id">The identifier of the package.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The package.</returns>
    [HttpGet("all/{id}")]
    [Description("Consultar cualquier paquete por id")]
    [ProducesResponseType<PackageDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAnyPackageById(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await mediator.Send(new GetPackageByIdQuery(id, ForSaleOnly: false), cancellationToken));
    }

    /// <summary>
    /// Quotes a package
    /// </summary>
    /// <remarks>
    /// Prices a package with the values chosen for its components. Without a token, it is the catalog price. With a token,
    /// it is the price for the residential complex of the session: when it extends a package it already has, the unused
    /// part is credited, its credit balance is applied and the period ends with its license.
    /// </remarks>
    /// <param name="data">The package and the values chosen.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The quote.</returns>
    [HttpPost("quote")]
    [Description("Cotizar un paquete")]
    [AllowAnonymous]
    public async Task<IActionResult> Quote([FromBody] PackageSelectionInput data, CancellationToken cancellationToken)
    {
        // Solo la copropiedad de una sesión: sin ella, la cabecera X-Tenant no basta para ver el saldo de otra.
        var tenant = userContext.IsAuthenticated ? userContext.Tenant : Guid.Empty;

        return Ok(await mediator.Send(new QuotePackageQuery(data.PackageId, data.Selections, tenant), cancellationToken));
    }

    /// <summary>
    /// Creates a package
    /// </summary>
    /// <remarks>
    /// Prices are written in major units of the currency and the tax rate as a percentage. The client generates the
    /// identifier, so the request can be sent again safely after a network failure.
    /// </remarks>
    /// <param name="data">The package.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The package was created.</returns>
    [HttpPost]
    [Description("Crear un paquete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CreatePackage([FromBody] CreatePackageDto data, CancellationToken cancellationToken)
    {
        await mediator.Send(mapper.Map<CreatePackageCommand>(data), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Updates a package
    /// </summary>
    /// <remarks>
    /// What was already bought does not change: each order keeps its copy of the package.
    /// </remarks>
    /// <param name="id">The identifier of the package.</param>
    /// <param name="data">The new data of the package.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The package was updated.</returns>
    [HttpPut("{id}")]
    [Description("Actualizar un paquete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdatePackage(Guid id, [FromBody] UpdatePackageDto data, CancellationToken cancellationToken)
    {
        data.Id = id;

        await mediator.Send(mapper.Map<UpdatePackageCommand>(data), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Deletes a package
    /// </summary>
    /// <remarks>
    /// The package is no longer sold nor renewed. What was already bought lasts until its end.
    /// </remarks>
    /// <param name="id">The identifier of the package.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The package was deleted.</returns>
    [HttpDelete("{id}")]
    [Description("Eliminar un paquete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeletePackage(Guid id, CancellationToken cancellationToken)
    {
        await mediator.Send(new DeletePackageCommand(id), cancellationToken);

        return NoContent();
    }
}
