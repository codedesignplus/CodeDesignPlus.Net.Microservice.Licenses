using System;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.Order.DataTransferObjects;

/// <summary>
/// What the client does after a payment is started.
/// </summary>
public enum NextActionType
{
    /// <summary>
    /// Nothing: the order is already settled.
    /// </summary>
    None,
    /// <summary>
    /// Send the buyer to <c>redirectUrl</c>, the checkout of the payment gateway.
    /// </summary>
    Redirect,
    /// <summary>
    /// Show the payment widget of the gateway inside the page.
    /// </summary>
    DisplayWidget,
    /// <summary>
    /// Wait: the gateway confirms the payment later. Read the order to know the outcome.
    /// </summary>
    WaitConfirmation
}

/// <summary>
/// The outcome of starting the payment of an order.
/// </summary>
public class PaymentResponse
{
    /// <summary>
    /// The order whose payment was started. When a renewal or a change was already waiting for its payment, it is that order and not the one sent: read <c>GET /api/Order/{id}</c> with this identifier to follow the payment.
    /// </summary>
    /// <example>c4f2a8e1-7b3d-4a9c-8e5f-2b6d1a0c9e73</example>
    public Guid Id { get; set; }
    /// <summary>
    /// Whether the payment could be started.
    /// </summary>
    /// <example>true</example>
    public bool Success { get; set; }
    /// <summary>
    /// The identifier of the payment.
    /// </summary>
    /// <example>8e1b5c3a-9d2f-4a7e-b6c0-3f4a2d1e5b98</example>
    public Guid PaymentId { get; set; }
    /// <summary>
    /// What the client does next.
    /// </summary>
    /// <example>Redirect</example>
    public NextActionType NextAction { get; set; }
    /// <summary>
    /// Where to send the buyer when <c>nextAction</c> is <c>Redirect</c>: the checkout of the payment gateway.
    /// </summary>
    /// <example>https://checkout.wompi.co/l/VPOS_tby2Ad</example>
    public string? RedirectUrl { get; set; }
    /// <summary>
    /// Additional data of the payment gateway.
    /// </summary>
    /// <example>{}</example>
    public Dictionary<string, string> Metadata { get; set; } = [];
    /// <summary>
    /// Whether the order was settled without going to the gateway, because the credit and the credit balance covered the whole price. Then <c>nextAction</c> is <c>None</c>.
    /// </summary>
    /// <example>false</example>
    public bool ConfirmedWithoutPayment { get; set; }
}
