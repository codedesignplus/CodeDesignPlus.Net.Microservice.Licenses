using CodeDesignPlus.Net.gRpc.Clients.Abstractions;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.DomainEvents;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.Order.Commands.CompleteProvisioningStep;

public class CompleteProvisioningStepCommandHandler(
    IOrderRepository orderRepository,
    IPubSub pubsub,
    ILiveChannelGrpc liveChannel
) : ICommandHandler<CompleteProvisioningStepCommand>
{
    private static readonly IReadOnlyList<string> RequiredSteps = Domain.ValueObjects.ProvisioningStep.RequiredForPurchase;

    public async ValueTask<Unit> Handle(CompleteProvisioningStepCommand request, CancellationToken cancellationToken)
    {
        ApplicationGuard.IsNull(request, Errors.InvalidRequest);

        // Atomic push: adds step to ProvisioningHistory only if not already completed (idempotent)
        // Returns the updated document or null if step was already completed
        var order = await orderRepository.CompleteProvisioningStepAtomicAsync(request.OrderId, request.StepName, cancellationToken);

        if (order is null)
            return Unit.Value;

        // Check if all required steps are now completed
        var completedSteps = order.ProvisioningHistory
            .Where(s => s.Status == ProvisioningStepStatus.Completed)
            .Select(s => s.StepName)
            .ToHashSet();

        if (!RequiredSteps.All(completedSteps.Contains))
            return Unit.Value;

        if (order.ProvisioningStatus == ProvisioningStatus.Completed)
            return Unit.Value;

        // All steps completed. Only the status changes: a full UpdateAsync with this copy could erase a receipt
        // attached in between (pendings/080). The conditional write also makes the last two steps race safe:
        // whichever arrives second completes the order, once.
        if (!await orderRepository.MarkProvisioningCompletedAsync(order.Id, cancellationToken))
            return Unit.Value;

        order.SetProvisioningCompleted();

        await pubsub.PublishAsync(order.GetAndClearEvents(), cancellationToken);

        // Efimero: la fase 1 hizo consultable la compra. /purchase/processing reconcilia contra
        // GET Order/{id}, que ya trae PaymentStatus, ProvisioningStatus y el recibo, asi que quien
        // cierre el navegador se entera igual al volver.
        await liveChannel.PushToUserAsync(
            order.Buyer.BuyerId,
            "OrderFullyProvisioned",
            new
            {
                orderId = order.Id,
                tenantId = order.TenantDetail.Id
            },
            order.TenantDetail.Id,
            cancellationToken: cancellationToken);

        return Unit.Value;
    }
}
