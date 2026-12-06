using CodeDesignPlus.Net.gRpc.Clients.Abstractions;
using CodeDesignPlus.Net.Microservice.Emails.gRpc;
using CodeDesignPlus.Net.gRpc.Clients.Services.FileStorage;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.DomainEvents;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Order.Services;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.Order.Commands.UpdateStateOrder;

public class UpdateStateOrderCommandHandler(
    IOrderRepository orderRepository,
    IPubSub pubsub,
    ILiveChannelGrpc liveChannel,
    IEmailGrpc emailGrpc,
    IFileStorageGrpc fileStorage,
    ICurrencyGrpc currencyGrpc,
    ISubscriptionSettlement settlement,
    IPurchaseEmails purchaseEmails,
    ILogger<UpdateStateOrderCommandHandler> logger
) : ICommandHandler<UpdateStateOrderCommand>
{
    /// <summary>El target de ms-filestorage de los recibos de compra.</summary>
    public const string ReceiptTarget = "licenses-pdf";

    public async ValueTask<Unit> Handle(UpdateStateOrderCommand request, CancellationToken cancellationToken)
    {
        ApplicationGuard.IsNull(request, Errors.InvalidRequest);

        var order = await orderRepository.FindAsync<OrderAggregate>(request.ReferenceId, cancellationToken);
        ApplicationGuard.IsNull(order, Errors.OrderNotFound);

        var previousStatus = order.PaymentStatus;

        // Una reentrega del mismo resultado no cambia nada, y no debe regenerar el recibo ni reenviar el correo. Lo que
        // sigue al pago de una renovación o un cambio sí se repasa: es idempotente, y si la entrega anterior se cayó a
        // mitad, aquí se completa.
        if (request.PaymentStatus == previousStatus)
        {
            await SettleAsync(order, cancellationToken);

            return Unit.Value;
        }

        order.SetPaymentStatus(request.PaymentStatus, order.Buyer.BuyerId, await PeriodStartAsync(order, request.PaymentStatus, cancellationToken), request.FailureReason, request.ProviderMessage, await LicensePeriodEndAsync(order, request.PaymentStatus, cancellationToken), request.PaymentMethodType, request.CardType, await AdditionPeriodEndAsync(order, request.PaymentStatus, cancellationToken));

        // Escritura condicional: si el webhook y la conciliacion aplican el mismo pago a la vez, solo uno gana, y
        // solo ese publica el aprovisionamiento. Nunca UpdateAsync: el documento entero pisaria los pasos que
        // ms-tenants y ms-users marcan en cuanto sale el evento (pendings/080).
        if (!await orderRepository.ApplyPaymentStatusAsync(order, previousStatus, cancellationToken))
            return Unit.Value;

        await pubsub.PublishAsync(order.GetAndClearEvents(), cancellationToken);

        await SettleAsync(order, cancellationToken);

        if (request.PaymentStatus == PaymentStatus.Succeeded && order.SupersededBy is not null)
        {
            // Lo pagado quedó como saldo a favor: ni recibo de licencia ni correo de renovación.
            return Unit.Value;
        }

        if (request.PaymentStatus == PaymentStatus.Succeeded && order.LicenseApplicationFailed)
        {
            // El pago quedó registrado, pero la licencia no llegó a la copropiedad: sin comprobante ni correo de algo que no
            // se aplicó. La orden queda en PartiallyFailed, visible en /management/system/orders (pendings/738).
            logger.LogError("Order {OrderId} of tenant {TenantId} was paid but its license could not be applied: {Error}", order.Id, order.TenantDetail.Id, order.ProvisioningHistory[^1].Error);

            await NotifyLicenseApplicationFailedAsync(order, cancellationToken);

            return Unit.Value;
        }

        if (request.PaymentStatus == PaymentStatus.Succeeded)
        {
            try
            {
                // Efimero: la fase 1 hizo consultable la compra. /purchase/processing reconcilia
                // contra GET Order/{id}, que ya trae PaymentStatus, ProvisioningStatus y el recibo.
                await liveChannel.PushToUserAsync(
                    order.Buyer.BuyerId,
                    "OrderPaymentSucceeded",
                    new
                    {
                        orderId = order.Id,
                        status = "PaymentSucceeded"
                    },
                    order.TenantDetail.Id,
                    cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to send SignalR notification for Order {OrderId}. Non-critical.", order.Id);
            }

            try
            {
                var currency = await currencyGrpc.GetCurrencyAsync(code: order.Total.Currency, cancellationToken: cancellationToken);
                var variables = ReceiptEmailVariables.Build(order, currency);
                var tenant = order.TenantDetail.Id;

                var pdfRequest = new GeneratePdfRequest
                {
                    // Una renovación o un cambio muestran el crédito aplicado y lo pagado, no solo el precio (pendings/738).
                    TemplateType = ReceiptEmailVariables.ReceiptTemplateOf(order),
                    Tenant = tenant.ToString()
                };

                foreach (var kvp in variables)
                    pdfRequest.Values.Add(kvp.Key, kvp.Value);

                var pdfResult = await emailGrpc.GeneratePdfAsync(pdfRequest, cancellationToken);

                if (pdfResult.Success)
                {
                    // Por ms-filestorage y no directo al blob: así queda en licenses-pdf/{id}/ con su registro, que es lo
                    // que permite darlo de baja y descargarlo con sus permisos (pendings/260, regla 56).
                    var stored = await fileStorage.UploadAsync(new UploadFileRequest
                    {
                        Id = Guid.NewGuid().ToString(),
                        Tenant = tenant.ToString(),
                        UploadedBy = order.Buyer.BuyerId.ToString(),
                        Target = ReceiptTarget,
                        // El nombre dice qué se pagó: una renovación ya no llega como «PurchaseReceipt.pdf» (pendings/738).
                        FileName = ReceiptText.ReceiptFileName(order),
                        Content = pdfResult.PdfContent,
                    }, cancellationToken);

                    // La referencia se guarda en la orden, no la URL firmada: la firma caduca a los 7 dias.
                    // Antes solo viajaba adjunta al correo y aqui se calculaba una `receiptUrl` que nadie leia,
                    // asi que la pantalla de compra no tenia de donde sacar el recibo.
                    order.AttachReceipt(Guid.Parse(stored.Id), stored.FileName, stored.Target, order.Buyer.BuyerId);

                    // Una orden que se factura no manda el correo ahora: espera a su factura electrónica para adjuntarla
                    // (pendings/661, paso 4). Se escribe con el recibo, así el consumidor de la factura y el job lo leen.
                    var waitsUntil = purchaseEmails.WaitsUntil(order);

                    if (waitsUntil is { } until)
                    {
                        order.WaitForInvoiceBeforeEmail(until);
                    }

                    // Solo el recibo: a estas alturas los pasos de aprovisionamiento ya se estan marcando.
                    await orderRepository.AttachReceiptAsync(order.Id, order.Receipt!, waitsUntil, order.Buyer.BuyerId, cancellationToken);

                    if (waitsUntil is null)
                    {
                        await purchaseEmails.SendReceiptAsync(order, cancellationToken);
                    }
                    else
                    {
                        // La factura pudo validarse mientras se generaba el recibo: si ya está, sale con ella.
                        await purchaseEmails.SendDueAsync(order.Id, cancellationToken);
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to generate/send receipt email for Order {OrderId}. Non-critical.", order.Id);
            }
        }

        return Unit.Value;
    }

    /// <summary>
    /// Desde cuándo paga la orden si este resultado la aprueba: una renovación pagada por adelantado empieza donde termina
    /// lo ya pagado, no hoy (pendings/735); lo demás empieza al pagarse.
    /// </summary>
    private async Task<Instant?> PeriodStartAsync(OrderAggregate order, PaymentStatus status, CancellationToken cancellationToken)
    {
        if (status != PaymentStatus.Succeeded || order.Type != OrderType.Renewal || order.SupersededBy is not null)
        {
            return null;
        }

        var now = SystemClock.Instance.GetCurrentInstant();
        var paid = await orderRepository.FindPaidByTenantAsync(order.TenantDetail.Id, cancellationToken);
        var subscription = Domain.ServiceDomain.SubscriptionTimeline.From(paid.Where(x => x.Id != order.Id));

        return subscription is not null && subscription.PaidThrough > now ? subscription.PaidThrough : now;
    }

    /// <summary>
    /// En una orden de paquete con licencia anual, hasta cuándo va el periodo de la licencia en curso: ahí vence el paquete
    /// (pendings/739). Con licencia mensual el paquete dura un año y no hace falta.
    /// </summary>
    private async Task<Instant?> LicensePeriodEndAsync(OrderAggregate order, PaymentStatus status, CancellationToken cancellationToken)
    {
        if (status != PaymentStatus.Succeeded || order.Type != OrderType.Package || !Domain.ServiceDomain.PackageTerm.IsCoterminous(order.License.BillingType))
        {
            return null;
        }

        var now = SystemClock.Instance.GetCurrentInstant();
        var subscription = Domain.ServiceDomain.SubscriptionTimeline.From(await orderRepository.FindPaidByTenantAsync(order.TenantDetail.Id, cancellationToken));

        return subscription?.CurrentAt(now).PeriodEnd;
    }

    /// <summary>
    /// El fin del paquete al que suma una orden de un consumible (pendings/744): lo añadido vence con él.
    /// </summary>
    private async Task<Instant?> AdditionPeriodEndAsync(OrderAggregate order, PaymentStatus status, CancellationToken cancellationToken)
    {
        var addition = order.Type == OrderType.Package ? (order.Packages ?? []).FirstOrDefault(x => x.AddsToReplaced == true && x.ReplacesLineId is not null) : null;

        if (status != PaymentStatus.Succeeded || addition is null)
        {
            return null;
        }

        var paid = Domain.ServiceDomain.PackageTerm.PaidLines(await orderRepository.FindPaidWithPackagesByTenantAsync(order.TenantDetail.Id, cancellationToken) ?? []);

        return paid.Where(x => x.Line.LineId == addition.ReplacesLineId).Select(x => x.Line.PeriodEnd).FirstOrDefault();
    }

    private Task SettleAsync(OrderAggregate order, CancellationToken cancellationToken)
    {
        // Sin licencia aplicada no se inactiva la anterior ni se mueve el saldo: la copropiedad sigue con la que tenía.
        if (order.Type == OrderType.Purchase || order.LicenseApplicationFailed)
        {
            return Task.CompletedTask;
        }

        return order.PaymentStatus switch
        {
            PaymentStatus.Succeeded => settlement.SettleAsync(order, cancellationToken),
            PaymentStatus.Failed or PaymentStatus.Expired => settlement.ReleaseAsync(order, cancellationToken),
            _ => Task.CompletedTask,
        };
    }

    /// <summary>
    /// Le dice a quien pagó, en vivo, que la licencia no se pudo aplicar, con el mismo aviso que un aprovisionamiento fallido.
    /// </summary>
    private async Task NotifyLicenseApplicationFailedAsync(OrderAggregate order, CancellationToken cancellationToken)
    {
        try
        {
            await liveChannel.PushToUserAsync(
                order.Buyer.BuyerId,
                "OrderProvisioningFailed",
                new
                {
                    orderId = order.Id,
                    stepName = ProvisioningStep.LicenseApplication,
                    message = order.ProvisioningHistory[^1].Error
                },
                order.TenantDetail.Id,
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to send SignalR notification for Order {OrderId}. Non-critical.", order.Id);
        }
    }
}
