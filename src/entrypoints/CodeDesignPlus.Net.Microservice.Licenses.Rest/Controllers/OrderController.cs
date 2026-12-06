using System.ComponentModel;
using CodeDesignPlus.Net.Core.Abstractions.Models.Pager;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Order.DataTransferObjects;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Order.Queries.GetAnyOrderReceiptUrl;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Order.Queries.GetOrderReceiptUrl;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects;

namespace CodeDesignPlus.Net.Microservice.Licenses.Rest.Controllers;

/// <summary>
/// Orders: each purchase, renewal or change of a license and each purchase of an add-on package, with its payment, its
/// receipt and the setup of the residential complex. This is also where a new residential complex buys its license.
/// </summary>
/// <remarks>
/// Every route needs a token.
/// </remarks>
/// <param name="mediator">Mediator instance for sending commands and queries.</param>
/// <param name="mapper">Mapper instance for mapping between DTOs and commands/queries.</param>
/// <param name="userContext">User context for accessing the authenticated user's tenant.</param>
[Route("api/[controller]")]
[ApiController]
[Description("Órdenes de compra de licencias y paquetes")]
public class OrderController(IMediator mediator, IMapper mapper, IUserContext userContext) : ControllerBase
{
    /// <summary>
    /// Lists every order
    /// </summary>
    /// <remarks>
    /// The platform view: the orders of every residential complex. Filter, sort and page with the query parameters.
    /// For example, the latest first: <c>orderBy=createdAt&amp;orderType=Descending</c>.
    /// </remarks>
    /// <param name="criteria">Filters, order and paging.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A page of orders.</returns>
    [HttpGet("all")]
    [Description("Consultar todas las órdenes")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Pagination<OrderDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ProblemDetails))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError, Type = typeof(ProblemDetails))]
    public async Task<IActionResult> GetAllOrders([FromQuery] C.Criteria criteria, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetAllOrdersQuery(criteria), cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Gets any order
    /// </summary>
    /// <remarks>
    /// The platform view: the order whatever its residential complex.
    /// </remarks>
    /// <param name="id">The identifier of the order.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The order.</returns>
    [HttpGet("all/{id}")]
    [Description("Consultar cualquier orden por id")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(OrderDto))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ProblemDetails))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError, Type = typeof(ProblemDetails))]
    public async Task<IActionResult> GetAnyOrderById(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetAnyOrderByIdQuery(id), cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Gets the receipt link of any order
    /// </summary>
    /// <remarks>
    /// The platform view of <c>GET /api/Order/{id}/receipt-url</c>: works for the order of any residential complex.
    /// </remarks>
    /// <param name="id">The identifier of the order.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A signed link to download the receipt. Without a receipt yet, the answer is 204.</returns>
    [HttpGet("all/{id}/receipt-url")]
    [Description("Obtener el enlace del comprobante de cualquier orden")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(string))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ProblemDetails))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError, Type = typeof(ProblemDetails))]
    public async Task<IActionResult> GetAnyOrderReceiptUrl(Guid id, CancellationToken cancellationToken)
    {
        var url = await mediator.Send(new GetAnyOrderReceiptUrlQuery(id), cancellationToken);

        return string.IsNullOrEmpty(url) ? NoContent() : Ok(url);
    }

    /// <summary>
    /// Lists my orders
    /// </summary>
    /// <remarks>
    /// The orders of the residential complex of the session and the ones the user made. Filter, sort and page with the
    /// query parameters.
    /// </remarks>
    /// <param name="criteria">Filters, order and paging.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A page of orders.</returns>
    [HttpGet]
    [Description("Consultar mis órdenes")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Pagination<OrderDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ProblemDetails))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError, Type = typeof(ProblemDetails))]
    public async Task<IActionResult> GetMyOrders([FromQuery] C.Criteria criteria, CancellationToken cancellationToken)
    {
        var query = new GetMyOrdersQuery(criteria);

        var result = await mediator.Send(query, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Gets an order
    /// </summary>
    /// <remarks>
    /// An order of the residential complex of the session or made by the user. Read it after starting a payment to follow
    /// its outcome: <c>paymentStatus</c> and <c>provisioningStatus</c>.
    /// </remarks>
    /// <param name="id">The identifier of the order.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The order.</returns>
    [HttpGet("{id}")]
    [Description("Consultar una orden por id")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(OrderDto))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ProblemDetails))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError, Type = typeof(ProblemDetails))]
    public async Task<IActionResult> GetOrderById(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetOrderByIdQuery(id), cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Gets the receipt link of an order
    /// </summary>
    /// <remarks>
    /// The link is signed and expires, so ask for a new one each time the receipt is shown instead of storing it. An order
    /// has no receipt until its payment is approved; meanwhile the answer is 204.
    /// </remarks>
    /// <param name="id">The identifier of the order.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A signed link to download the receipt. Without a receipt yet, the answer is 204.</returns>
    [HttpGet("{id}/receipt-url")]
    [Description("Obtener el enlace del comprobante de una orden")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(string))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError, Type = typeof(ProblemDetails))]
    public async Task<IActionResult> GetOrderReceiptUrl(Guid id, CancellationToken cancellationToken)
    {
        var url = await mediator.Send(new GetOrderReceiptUrlQuery(id), cancellationToken);

        return string.IsNullOrEmpty(url) ? NoContent() : Ok(url);
    }

    /// <summary>
    /// Gets the subscription of the residential complex
    /// </summary>
    /// <remarks>
    /// The license of the residential complex of the session, until when it is paid, where it stands in its validity, its
    /// add-on packages, the limits in force and its credit balance.
    /// </remarks>
    /// <param name="licenseId">Ignored: the subscription is the residential complex's, whatever its license. Accepted for compatibility.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The subscription.</returns>
    [HttpGet("subscription")]
    [Description("Consultar la suscripción de la copropiedad")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SubscriptionDto))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ProblemDetails))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(ProblemDetails))]
    [ProducesResponseType(StatusCodes.Status500InternalServerError, Type = typeof(ProblemDetails))]
    public async Task<IActionResult> GetSubscription([FromQuery] Guid? licenseId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetSubscriptionQuery(userContext.Tenant), cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Buys a license
    /// </summary>
    /// <remarks>
    /// Buys a license for a new residential complex and starts its payment. Send the buyer to <c>redirectUrl</c> when
    /// <c>nextAction</c> is <c>Redirect</c>, and follow the outcome with <c>GET /api/Order/{id}</c>. Once the payment is
    /// approved, the residential complex and its administrator are created and the receipt is emailed.
    /// The client generates the order identifier once per attempt, so the request can be sent again safely.
    /// </remarks>
    /// <param name="id">The identifier of the order.</param>
    /// <param name="data">The buyer, the license, the residential complex and the add-on packages.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The payment was started.</returns>
    [HttpPost("{id}")]
    [Description("Comprar una licencia")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PaymentResponse))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ProblemDetails))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError, Type = typeof(ProblemDetails))]
    public async Task<IActionResult> PayOrder(Guid id, [FromBody] PayOrderDto data, CancellationToken cancellationToken)
    {
        data.Id = id;

        var response = await mediator.Send(mapper.Map<PayOrderCommand>(data), cancellationToken);

        return Ok(response);
    }
}


