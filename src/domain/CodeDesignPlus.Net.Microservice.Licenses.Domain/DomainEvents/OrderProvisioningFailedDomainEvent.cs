namespace CodeDesignPlus.Net.Microservice.Licenses.Domain.DomainEvents;

/// <summary>
/// Una orden pagada no se pudo aplicar.
/// </summary>
/// <param name="aggregateId">La orden.</param>
/// <param name="stepName">El paso que falló.</param>
/// <param name="error">El motivo.</param>
/// <param name="buyerId">Quién compró.</param>
/// <param name="eventId">El identificador del evento.</param>
/// <param name="occurredAt">Cuándo ocurrió.</param>
/// <param name="metadata">Los metadatos.</param>
/// <param name="tenantId">El tenant de la orden; nulo en los eventos anteriores a este campo.</param>
/// <param name="tenantName">El nombre del tenant en la orden; nulo en los eventos anteriores a este campo.</param>
[EventKey<OrderAggregate>(1, "OrderProvisioningFailedDomainEvent")]
public class OrderProvisioningFailedDomainEvent(
    Guid aggregateId,
    string stepName,
    string error,
    Guid buyerId,
    Guid? eventId = null,
    Instant? occurredAt = null,
    Dictionary<string, object>? metadata = null,
    Guid? tenantId = null,
    string? tenantName = null
) : DomainEvent(aggregateId, eventId, occurredAt, metadata)
{
    public string StepName { get; } = stepName;
    public string Error { get; } = error;
    public Guid BuyerId { get; } = buyerId;

    /// <summary>
    /// El tenant de la orden, para quien no puede consultarla. En una compra puede no existir todavía: es lo que falló.
    /// </summary>
    public Guid? TenantId { get; } = tenantId;

    /// <summary>
    /// El nombre del tenant, como quedó en la orden.
    /// </summary>
    public string? TenantName { get; } = tenantName;

    public static OrderProvisioningFailedDomainEvent Create(Guid aggregateId, string stepName, string error, Guid buyerId, Guid? tenantId, string? tenantName)
        => new(aggregateId, stepName, error, buyerId, tenantId: tenantId, tenantName: tenantName);
}
