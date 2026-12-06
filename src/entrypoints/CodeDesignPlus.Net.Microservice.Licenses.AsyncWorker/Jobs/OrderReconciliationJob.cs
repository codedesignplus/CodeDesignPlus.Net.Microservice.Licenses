using CodeDesignPlus.Net.gRpc.Clients.Abstractions;
using CodeDesignPlus.Net.Hangfire.Abstractions;
using CodeDesignPlus.Net.Hangfire.Abstractions.Attributes;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.DomainEvents;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.Repositories;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Order.Commands.UpdateStateOrder;
using Hangfire;
using Mediator;
using Microsoft.Extensions.Logging;

namespace CodeDesignPlus.Net.Microservice.Licenses.AsyncWorker.Jobs;

/// <summary>
/// Recurring job (every 3 minutes) that detects and recovers stuck license orders.
/// - PaymentPending orders stuck > 10 min: queries ms-payments gRPC for actual payment status.
/// - InProgress orders stuck > 5 min: re-publishes provisioning event for downstream consumers,
///   hasta un maximo de OrderAggregate.MaxProvisioningAttempts; agotados, marca PartiallyFailed.
/// </summary>
[RecurringJobOptions("*/3 * * * *", jobId: "order-reconciliation-job")]
public class OrderReconciliationJob(
    IOrderRepository orderRepository,
    IPubSub pubsub,
    IPaymentGrpc paymentGrpc,
    IMediator mediator,
    ILogger<OrderReconciliationJob> logger
) : IRecurrentJob
{
    private static readonly Duration PaymentPendingThreshold = Duration.FromMinutes(10);
    private static readonly Duration InProgressThreshold = Duration.FromMinutes(5);
    private const int BatchSize = 20;

    /// <inheritdoc/>
    [DisableConcurrentExecution(timeoutInSeconds: 5 * 60)]
    public async Task ExecuteAsync(IJobCancellationToken jobCancellationToken)
    {
        var ct = jobCancellationToken.ShutdownToken;

        await ReconcilePaymentPendingOrdersAsync(ct);
        await ReconcileInProgressOrdersAsync(ct);
    }

    private async Task ReconcilePaymentPendingOrdersAsync(CancellationToken cancellationToken)
    {
        var stuckOrders = await orderRepository.FindStuckOrdersAsync(
            ProvisioningStatus.PaymentPending, PaymentPendingThreshold, BatchSize, cancellationToken);

        foreach (var order in stuckOrders)
        {
            try
            {
                logger.LogWarning("Reconciling stuck PaymentPending order {OrderId} (PaymentId: {PaymentId})", order.Id, order.PaymentId);

                var response = await paymentGrpc.GetPaymentStatusAsync(order.PaymentId, cancellationToken);
                var paymentStatus = (PaymentStatus)(int)response.Status;

                if (paymentStatus is PaymentStatus.Succeeded or PaymentStatus.Failed or PaymentStatus.Expired)
                {
                    // El mismo comando que usa el webhook: aplica el pago con una escritura condicional (si el
                    // webhook llega a la vez, solo uno gana) y, si se aprobo, genera el recibo y envia el correo.
                    // Antes el job aplicaba el pago por su cuenta y esas compras se quedaban sin recibo ni correo
                    // (pendings/080).
                    await mediator.Send(new UpdateStateOrderCommand(order.Id, paymentStatus), cancellationToken);

                    logger.LogInformation("Reconciled order {OrderId}: payment {Status}.", order.Id, paymentStatus);

                    continue;
                }

                // Sin desenlace todavía: se mueve su marca para que no ocupe el lote en cada ciclo y deje sin revisar a las
                // siguientes. La consulta recoge también las que nunca se actualizaron (pendings/738).
                await orderRepository.TouchPaymentPendingAsync(order.Id, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to reconcile PaymentPending order {OrderId}. Will retry next cycle.", order.Id);

                await TouchQuietlyAsync(order.Id, cancellationToken);
            }
        }
    }

    private async Task TouchQuietlyAsync(Guid orderId, CancellationToken cancellationToken)
    {
        try
        {
            await orderRepository.TouchPaymentPendingAsync(orderId, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to move the reconciliation mark of order {OrderId}.", orderId);
        }
    }

    private async Task ReconcileInProgressOrdersAsync(CancellationToken cancellationToken)
    {
        var stuckOrders = await orderRepository.FindStuckOrdersAsync(
            ProvisioningStatus.InProgress, InProgressThreshold, BatchSize, cancellationToken);

        foreach (var order in stuckOrders)
        {
            try
            {
                var completedSteps = order.ProvisioningHistory
                    .Where(s => s.Status == ProvisioningStepStatus.Completed)
                    .Select(s => s.StepName)
                    .ToHashSet();

                var required = Domain.ValueObjects.ProvisioningStep.RequiredForPurchase;

                if (required.All(completedSteps.Contains))
                {
                    // Escrituras parciales en todo el job: un UpdateAsync con esta copia borraria los pasos que
                    // ms-tenants y ms-users marcan mientras tanto (pendings/080).
                    if (await orderRepository.MarkProvisioningCompletedAsync(order.Id, cancellationToken))
                    {
                        order.SetProvisioningCompleted();
                        await pubsub.PublishAsync(order.GetAndClearEvents(), cancellationToken);
                    }


                    logger.LogInformation("Reconciled order {OrderId}: all steps completed, marked as Completed.", order.Id);
                    continue;
                }

                var missing = string.Join(", ", required.Except(completedSteps));

                // Rendirse tambien es parte del trabajo. Sin tope, un fallo permanente --un dato invalido,
                // una colision de nombre, una cuota agotada-- se reintenta cada cinco minutos para siempre
                // sobre un pedido YA COBRADO, y nadie se entera. PartiallyFailed saca el pedido de este
                // bucle, porque el job solo recoge PaymentPending e InProgress, y lo deja visible en
                // /management/system/orders filtrando por estado. Pendiente 139.
                if (order.HasExhaustedProvisioningAttempts)
                {
                    logger.LogError(
                        "Order {OrderId} exhausted its {Max} provisioning attempts. Missing steps: {Missing}. Giving up.",
                        order.Id, OrderAggregate.MaxProvisioningAttempts, missing);

                    order.FailProvisioningStep(
                        Domain.ValueObjects.ProvisioningStep.Provisioning,
                        $"El aprovisionamiento no pudo completarse tras {OrderAggregate.MaxProvisioningAttempts} intentos. Pasos pendientes: {missing}.",
                        order.Buyer.BuyerId);

                    if (await orderRepository.FailProvisioningAsync(order.Id, order.ProvisioningHistory[^1], order.Buyer.BuyerId, cancellationToken))
                        await pubsub.PublishAsync(order.GetAndClearEvents(), cancellationToken);

                    continue;
                }

                // El intento se anota ANTES de republicar, y solo el contador: ms-tenants y ms-users responden en
                // segundos y marcan sus pasos sobre la orden; guardar despues el documento entero los borraba
                // (pendings/080). Mover UpdatedAt es tambien lo que evita reprocesar el pedido en el ciclo siguiente.
                var attempt = await orderRepository.RegisterProvisioningAttemptAsync(order.Id, cancellationToken);

                if (attempt is null)
                    continue;

                logger.LogWarning("Reconciling stuck InProgress order {OrderId}, attempt {Attempt} of {Max}. Missing steps: {Missing}",
                    order.Id, attempt, OrderAggregate.MaxProvisioningAttempts, missing);

                // Con el periodo que se fijó al aprobarse el pago, no con uno calculado desde la creación (pendings/735).
                // Con sus paquetes: si el primer evento se perdió, la copropiedad nace con ellos (pendings/739).
                var @event = OrderPaidAndReadyForProvisioningDomainEvent.Create(order.Id, order.TenantDetail, order.ToLicenseTenant(), order.Buyer.BuyerId, order.ToPackageTenants());

                await pubsub.PublishAsync(@event, cancellationToken);

                logger.LogInformation("Re-published provisioning event for stuck order {OrderId}.", order.Id);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to reconcile InProgress order {OrderId}. Will retry next cycle.", order.Id);
            }
        }
    }
}
