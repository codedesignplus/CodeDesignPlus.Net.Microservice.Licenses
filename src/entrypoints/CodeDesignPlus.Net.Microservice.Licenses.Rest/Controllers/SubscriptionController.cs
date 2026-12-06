using System.ComponentModel;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Order.DataTransferObjects;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Subscriptions.Commands.ChangeSubscription;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Subscriptions.Commands.RenewSubscription;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Subscriptions.DataTransferObjects;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Subscriptions.Queries.GetChangeOptions;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Subscriptions;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Subscriptions.Commands.PurchasePackage;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Package.DataTransferObjects;

namespace CodeDesignPlus.Net.Microservice.Licenses.Rest.Controllers;

/// <summary>
/// The subscription of the residential complex of the session: renew it, change it to a greater license and buy
/// add-on packages.
/// </summary>
/// <remarks>
/// Every route acts on the residential complex of the token and needs one. The amounts are always computed by the
/// server: show the quote before paying and send the same choice to pay.
/// </remarks>
/// <param name="mediator">Mediator instance for sending commands and queries.</param>
/// <param name="mapper">Mapper instance for mapping between DTOs and commands.</param>
/// <param name="userContext">User context for accessing the authenticated user's tenant.</param>
[Route("api/[controller]")]
[ApiController]
[Description("Suscripción de la copropiedad")]
public class SubscriptionController(IMediator mediator, IMapper mapper, IUserContext userContext) : ControllerBase
{
    /// <summary>
    /// Renews the license
    /// </summary>
    /// <remarks>
    /// Starts the payment of one more period of the current license, with its add-on packages. When the credit balance
    /// covers the price, the renewal is confirmed without payment (<c>confirmedWithoutPayment</c>). If a renewal is
    /// already waiting for its payment, that order is reused and returned.
    /// </remarks>
    /// <param name="data">The order identifier, generated once per attempt by the client, and the packages to renew.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The payment was started, or the renewal was confirmed without payment.</returns>
    [HttpPost("renew")]
    [Description("Renovar la licencia")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PaymentResponse))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ProblemDetails))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError, Type = typeof(ProblemDetails))]
    public async Task<IActionResult> Renew([FromBody] RenewSubscriptionDto data, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(mapper.Map<RenewSubscriptionCommand>(data), cancellationToken);

        return Ok(response);
    }

    /// <summary>
    /// Lists the licenses to change to
    /// </summary>
    /// <remarks>
    /// The greater licenses the residential complex can change to, cheapest first, each one with its quote: the price of
    /// the new period, the credit for the unused part of the current license and what is left to pay. Empty when there
    /// is no greater license.
    /// </remarks>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The licenses with their quote.</returns>
    [HttpGet("change-options")]
    [Description("Consultar las licencias a las que se puede cambiar")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<ChangeOptionDto>))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError, Type = typeof(ProblemDetails))]
    public async Task<IActionResult> GetChangeOptions(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetChangeOptionsQuery(userContext.Tenant), cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Changes to a greater license
    /// </summary>
    /// <remarks>
    /// Starts the payment of the change. The unused part of the current license is credited; when the credit covers the
    /// price, the change is confirmed without payment and the rest stays as credit balance.
    /// </remarks>
    /// <param name="data">The order identifier, generated once per attempt by the client, and the license to change to.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The payment was started, or the change was confirmed without payment.</returns>
    [HttpPost("change")]
    [Description("Cambiar a una licencia mayor")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PaymentResponse))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ProblemDetails))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError, Type = typeof(ProblemDetails))]
    public async Task<IActionResult> Change([FromBody] ChangeSubscriptionDto data, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(mapper.Map<ChangeSubscriptionCommand>(data), cancellationToken);

        return Ok(response);
    }

    /// <summary>
    /// Quotes the renewal
    /// </summary>
    /// <remarks>
    /// What renewing the license costs with the add-on packages chosen. Without packages in the body, the current ones are
    /// renewed as they are.
    /// </remarks>
    /// <param name="data">The packages to renew.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The quote of the renewal.</returns>
    [HttpPost("renewal-quote")]
    [Description("Cotizar la renovación")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(RenewalQuoteDto))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ProblemDetails))]
    public async Task<IActionResult> RenewalQuote([FromBody] RenewalQuoteRequest data, CancellationToken cancellationToken)
    {
        return Ok(await mediator.Send(new GetRenewalQuoteQuery(userContext.Tenant, data?.Packages), cancellationToken));
    }

    /// <summary>
    /// Buys an add-on package
    /// </summary>
    /// <remarks>
    /// Buys a package, or extends one the residential complex already has, and starts its payment. When the credit covers
    /// the price, the purchase is confirmed without payment.
    /// </remarks>
    /// <param name="data">The order identifier, generated once per attempt by the client, the package and the values chosen.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The payment was started, or the purchase was confirmed without payment.</returns>
    [HttpPost("packages")]
    [Description("Comprar un paquete adicional")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PaymentResponse))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ProblemDetails))]
    public async Task<IActionResult> PurchasePackage([FromBody] PurchasePackageDto data, CancellationToken cancellationToken)
    {
        return Ok(await mediator.Send(mapper.Map<PurchasePackageCommand>(data), cancellationToken));
    }
}

/// <summary>
/// The add-on packages of a renewal quote.
/// </summary>
/// <param name="Packages">The packages to renew; null renews the current ones as they are, and an empty list renews none.</param>
public sealed record RenewalQuoteRequest(List<PackageSelectionInput>? Packages);
