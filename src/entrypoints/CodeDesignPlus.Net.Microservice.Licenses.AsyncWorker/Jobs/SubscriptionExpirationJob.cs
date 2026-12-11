using CodeDesignPlus.Net.Hangfire.Abstractions;
using CodeDesignPlus.Net.Hangfire.Abstractions.Attributes;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Options;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.Repositories;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ServiceDomain;
using CodeDesignPlus.Net.Security.Abstractions;
using CodeDesignPlus.Net.Security.Abstractions.Options;
using Hangfire;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CodeDesignPlus.Net.Microservice.Licenses.AsyncWorker.Jobs;

/// <summary>
/// Job diario que avisa de los vencimientos de las licencias: los días previos configurados, el día que vence y el día que
/// termina la gracia (pendings/736), con la gracia de <c>Security:GraceDays</c> (pendings/737).
/// </summary>
/// <remarks>
/// Publica <c>SubscriptionExpiringDomainEvent</c> y nada más: ms-licenses es de CodeDesignPlus y no sabe quién administra
/// una copropiedad. Kappali resuelve los destinatarios y envía el correo y la campana.
/// <para>
/// Las fechas son las del calendario de cada copropiedad. Cada aviso deja su constancia con un identificador derivado de
/// la copropiedad, el fin del periodo pagado y el día del aviso (regla 23): correr dos veces no repite nada, y una
/// renovación o un cambio de licencia, al mover el fin del periodo, cortan los avisos del anterior. Una copropiedad que
/// falla no impide avisar a las demás, pero el job falla al final para que el panel de Hangfire lo muestre.
/// </para>
/// <para>
/// Solo avisa a las copropiedades activas del directorio de ms-tenants: una dada de baja conserva sus órdenes durante el
/// plazo de la baja diferida (pendings/078), y avisarle que renueve sería escribirle a quien ya se fue (pendings/735).
/// </para>
/// <para>
/// Corre cada hora y avisa a cada copropiedad una vez al día, desde las 6:00 de su hora local (regla 80, pendings/791).
/// Antes corría a las 11:00 UTC, que son las 6:00 en Colombia: se conserva esa hora local. A esa hora ya empezó el día
/// cuyo aviso se calcula, y el administrador lo encuentra al empezar la jornada. La constancia diaria solo ahorra
/// corridas; el aviso no se repite por su identificador determinista. Los avisos guardados sin publicar se reintentan en
/// cada corrida, sin esperar la hora local. El cron no lleva zona: la hora local de cada copropiedad sale de su zona.
/// </para>
/// </remarks>
[RecurringJobOptions("0 * * * *", jobId: Id)]
public class SubscriptionExpirationJob(
    IOrderRepository orders,
    ISubscriptionNoticeRepository notices,
    IPubSub pubsub,
    ITenantDirectory tenants,
    ITenantCalendar calendar,
    IClock clock,
    IOptions<SubscriptionOptions> options,
    IOptions<SecurityOptions> security,
    ILogger<SubscriptionExpirationJob> logger
) : IRecurrentJob
{
    /// <summary>
    /// El identificador del job en Hangfire y de su constancia diaria por copropiedad.
    /// </summary>
    public const string Id = "subscription-expiration-job";

    /// <summary>
    /// La hora local desde la que se avisa a cada copropiedad.
    /// </summary>
    public const int LocalHour = 6;

    /// <inheritdoc/>
    [DisableConcurrentExecution(timeoutInSeconds: 10 * 60)]
    public Task ExecuteAsync(IJobCancellationToken jobCancellationToken) => RunAsync(jobCancellationToken.ShutdownToken);

    /// <summary>
    /// Reintenta los avisos sin publicar y emite los de las copropiedades cuya hora local ya llegó hoy.
    /// </summary>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>La tarea.</returns>
    /// <exception cref="InvalidOperationException">Si alguna copropiedad falló o no tiene zona horaria.</exception>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var failed = 0;

        var active = (await tenants.GetActiveTenantsAsync(cancellationToken)).ToHashSet();

        failed += await RepublishUnconfirmedAsync(active, clock.GetCurrentInstant(), cancellationToken);

        var due = await calendar.GetTenantsDueAsync(Id, LocalHour, cancellationToken);
        var emitted = 0;

        if (due.Tenants.Count > 0)
        {
            var paid = (await orders.FindAllPaidAsync(cancellationToken)).ToLookup(x => x.TenantDetail.Id);
            var withPackages = (await orders.FindAllPaidWithPackagesAsync(cancellationToken) ?? []).ToLookup(x => x.TenantDetail.Id);

            foreach (var tenant in due.Tenants)
            {
                try
                {
                    emitted += await NotifyAsync(paid[tenant.TenantId], withPackages[tenant.TenantId], tenant.Now.ToInstant(), cancellationToken) ? 1 : 0;

                    await calendar.MarkDoneAsync(Id, tenant, cancellationToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    failed++;
                    logger.LogError(ex, "Failed to evaluate the expiration notices of tenant {TenantId}.", tenant.TenantId);
                }
            }
        }

        if (emitted > 0)
        {
            logger.LogInformation("Subscription expiration notices emitted: {Emitted}.", emitted);
        }

        foreach (var tenant in due.WithoutZone)
        {
            logger.LogError("Tenant {TenantId} has no time zone: its expiration notices were not evaluated.", tenant);
        }

        // Sin esto, una copropiedad caída o sin zona sale en verde en el panel (regla 23).
        if (failed > 0 || due.WithoutZone.Count > 0)
        {
            throw new InvalidOperationException($"The expiration notices failed for {failed} tenant(s) and {due.WithoutZone.Count} tenant(s) have no time zone.");
        }
    }

    private async Task<bool> NotifyAsync(IEnumerable<OrderAggregate> tenantOrders, IEnumerable<OrderAggregate> packageOrders, Instant now, CancellationToken cancellationToken)
    {
        var subscription = SubscriptionTimeline.From(tenantOrders);

        if (subscription is null)
        {
            return false;
        }

        var settings = options.Value;
        // La gracia es la de Security, la misma que aplica el middleware de licencias (pendings/737): un solo número.
        var graceDays = security.Value.GraceDays;
        var notice = ExpirationNotices.Due(subscription.DaysRemaining(now), subscription.Standing(now, graceDays), subscription.DaysSinceGraceEnded(now, graceDays), settings.ReminderDays, graceDays, settings.NoticeCatchUpDays);

        if (notice is null)
        {
            return false;
        }

        // Los paquetes vigentes vencen o se suspenden con la licencia: el aviso los nombra (pendings/739).
        var packages = PackageTerm.Current(PackageTerm.PaidLines(packageOrders), now).Select(x => x.Line.Name).Distinct().ToList();

        var aggregate = SubscriptionNoticeAggregate.Create(subscription, notice, now, graceDays, SystemUser.Id, packages);

        // Persistir, publicar, confirmar (regla 23): si ya existía, ese aviso ya salió o lo reintenta la constancia.
        if (!await notices.CreateIfAbsentAsync(aggregate, cancellationToken))
        {
            return false;
        }

        await pubsub.PublishAsync(aggregate.GetAndClearEvents(), cancellationToken);
        await notices.MarkPublishedAsync(aggregate.Id, now, cancellationToken);

        return true;
    }

    private async Task<int> RepublishUnconfirmedAsync(HashSet<Guid> active, Instant now, CancellationToken cancellationToken)
    {
        var failed = 0;

        // El de una copropiedad dada de baja queda sin publicar: si la restauran, sale entonces.
        foreach (var notice in (await notices.FindUnpublishedAsync(cancellationToken)).Where(x => active.Contains(x.Tenant)))
        {
            try
            {
                // El mismo identificador de evento: quien avisa lo usa para no repetir el aviso si el anterior sí salió.
                await pubsub.PublishAsync(notice.ToEvent(), cancellationToken);
                await notices.MarkPublishedAsync(notice.Id, now, cancellationToken);
            }
            catch (Exception ex)
            {
                failed++;
                logger.LogError(ex, "Failed to republish the expiration notice {NoticeId} of tenant {TenantId}.", notice.Id, notice.Tenant);
            }
        }

        return failed;
    }
}
