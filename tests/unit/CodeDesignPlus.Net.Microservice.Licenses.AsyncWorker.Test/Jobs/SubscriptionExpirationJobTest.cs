using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CodeDesignPlus.Net.Core.Abstractions;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Options;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Test.Order;
using CodeDesignPlus.Net.Microservice.Licenses.AsyncWorker.Jobs;
using CodeDesignPlus.Net.Microservice.Licenses.Domain;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.DomainEvents;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.Repositories;
using CodeDesignPlus.Net.PubSub.Abstractions;
using CodeDesignPlus.Net.Security.Abstractions;
using CodeDesignPlus.Net.Security.Abstractions.Models;
using CodeDesignPlus.Net.Security.Abstractions.Options;
using Xunit;

namespace CodeDesignPlus.Net.Microservice.Licenses.AsyncWorker.Test.Jobs;

/// <summary>
/// El job de avisos de vencimiento (pendings/736): las etapas, el día en el calendario de la copropiedad y que correr dos
/// veces no repite el aviso.
/// </summary>
public class SubscriptionExpirationJobTest
{
    private readonly Mock<IOrderRepository> orders = new();
    private readonly Mock<ISubscriptionNoticeRepository> notices = new();
    private readonly Mock<IPubSub> pubsub = new();
    private readonly Mock<ITenantDirectory> tenants = new();
    private readonly Mock<ITenantCalendar> calendar = new();
    private readonly Mock<IClock> clock = new();
    private readonly List<SubscriptionExpiringDomainEvent> published = [];
    private readonly HashSet<Guid> stored = [];

    public SubscriptionExpirationJobTest()
    {
        tenants.Setup(x => x.GetActiveTenantsAsync(It.IsAny<CancellationToken>())).ReturnsAsync([TestOrders.TenantId]);
        notices.Setup(x => x.FindUnpublishedAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        notices.Setup(x => x.CreateIfAbsentAsync(It.IsAny<SubscriptionNoticeAggregate>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SubscriptionNoticeAggregate notice, CancellationToken _) => stored.Add(notice.Id));
        pubsub.Setup(x => x.PublishAsync(It.IsAny<IReadOnlyList<IDomainEvent>>(), It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyList<IDomainEvent>, CancellationToken>((events, _) => published.AddRange(events.OfType<SubscriptionExpiringDomainEvent>()))
            .Returns(Task.CompletedTask);
        pubsub.Setup(x => x.PublishAsync(It.IsAny<IDomainEvent>(), It.IsAny<CancellationToken>()))
            .Callback<IDomainEvent, CancellationToken>((@event, _) => published.AddRange(new[] { @event }.OfType<SubscriptionExpiringDomainEvent>()))
            .Returns(Task.CompletedTask);
    }

    private SubscriptionExpirationJob Job(int graceDays = 15) => new(
        orders.Object, notices.Object, pubsub.Object, tenants.Object, calendar.Object, clock.Object,
        Microsoft.Extensions.Options.Options.Create(new SubscriptionOptions { ReminderDays = [30, 15, 7, 1], NoticeCatchUpDays = 3 }),
        Microsoft.Extensions.Options.Options.Create(new SecurityOptions { GraceDays = graceDays }),
        new Mock<ILogger<SubscriptionExpirationJob>>().Object);

    /// <summary>
    /// Corre el job en un instante en el que la copropiedad de prueba, en Bogotá, ya llegó a su hora local.
    /// </summary>
    private Task RunAt(Instant now, int graceDays = 15)
    {
        clock.Setup(x => x.GetCurrentInstant()).Returns(now);
        Due([], new TenantLocalNow(TestOrders.TenantId, now.InZone(Bogota)));

        return Job(graceDays).RunAsync(CancellationToken.None);
    }

    /// <summary>
    /// Las copropiedades cuya hora local ya llegó hoy, y las que no tienen zona.
    /// </summary>
    private void Due(IReadOnlyList<Guid> withoutZone, params TenantLocalNow[] tenants) =>
        calendar.Setup(x => x.GetTenantsDueAsync(SubscriptionExpirationJob.Id, SubscriptionExpirationJob.LocalHour, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TenantsDue(tenants, withoutZone));

    private static readonly DateTimeZone Bogota = DateTimeZoneProviders.Tzdb["America/Bogota"];

    private static readonly DateTimeZone Tijuana = DateTimeZoneProviders.Tzdb["America/Tijuana"];

    /// <summary>
    /// A las 6 a. m. de Bogotá del día del aviso.
    /// </summary>
    private static Instant MorningOf(Instant end, int daysBefore) => end.InZone(DateTimeZoneProviders.Tzdb["America/Bogota"]).Date.PlusDays(-daysBefore).At(new LocalTime(6, 0)).InZoneStrictly(DateTimeZoneProviders.Tzdb["America/Bogota"]).ToInstant();

    [Theory]
    [InlineData(30, "Upcoming")]
    [InlineData(15, "Upcoming")]
    [InlineData(7, "Upcoming")]
    [InlineData(1, "Upcoming")]
    [InlineData(0, "Expired")]
    [InlineData(-16, "Blocked")]
    public async Task RunAsync_OnTheDayOfEachStage_PublishesThatStage(int daysBefore, string stage)
    {
        // Arrange
        var order = TestOrders.PaidFrom(Instant.FromUtc(2027, 3, 1, 15, 0));
        orders.Setup(x => x.FindAllPaidAsync(It.IsAny<CancellationToken>())).ReturnsAsync([order]);

        // Act
        await RunAt(MorningOf(order.PeriodEnd!.Value, daysBefore));

        // Assert
        var @event = Assert.Single(published);
        Assert.Equal((stage, daysBefore, TestOrders.TenantId), (@event.Stage, @event.DaysRemaining, @event.Tenant));
    }

    /// <summary>
    /// El job que corre dos veces el mismo día encuentra la constancia del aviso y no lo repite.
    /// </summary>
    [Fact]
    public async Task RunAsync_TwiceTheSameDay_PublishesTheNoticeOnce()
    {
        // Arrange
        var order = TestOrders.PaidFrom(Instant.FromUtc(2027, 3, 1, 15, 0));
        orders.Setup(x => x.FindAllPaidAsync(It.IsAny<CancellationToken>())).ReturnsAsync([order]);
        var now = MorningOf(order.PeriodEnd!.Value, 7);

        // Act
        await RunAt(now);
        await RunAt(now.Plus(Duration.FromHours(3)));

        // Assert
        Assert.Single(published);
    }

    /// <summary>
    /// Una renovación pagada mueve el fin del periodo: el aviso del vencimiento anterior ya no toca.
    /// </summary>
    [Fact]
    public async Task RunAsync_AfterARenewalPaid_DoesNotWarnAboutThePreviousEnd()
    {
        // Arrange
        var order = TestOrders.PaidFrom(Instant.FromUtc(2027, 3, 1, 15, 0));
        var renewal = TestOrders.PaidFrom(order.PeriodEnd!.Value);
        orders.Setup(x => x.FindAllPaidAsync(It.IsAny<CancellationToken>())).ReturnsAsync([order, renewal]);

        // Act
        await RunAt(MorningOf(order.PeriodEnd!.Value, 7));

        // Assert
        Assert.Empty(published);
    }

    /// <summary>
    /// Un aviso guardado cuyo evento no salió se publica otra vez con el mismo identificador, para que quien avisa no lo
    /// repita si el anterior sí había llegado.
    /// </summary>
    [Fact]
    public async Task RunAsync_ANoticeNotPublished_IsRepublishedWithTheSameEventId()
    {
        // Arrange
        var order = TestOrders.PaidFrom(Instant.FromUtc(2027, 3, 1, 15, 0));
        var subscription = Domain.ServiceDomain.SubscriptionTimeline.From([order])!;
        var pending = SubscriptionNoticeAggregate.Create(subscription, new Domain.ServiceDomain.ExpirationNotice(Domain.Enums.ExpirationStage.Upcoming, 7), MorningOf(order.PeriodEnd!.Value, 7), 15, Guid.Empty);
        notices.Setup(x => x.FindUnpublishedAsync(It.IsAny<CancellationToken>())).ReturnsAsync([pending]);
        orders.Setup(x => x.FindAllPaidAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);

        // Act
        await RunAt(MorningOf(order.PeriodEnd!.Value, 6));

        // Assert
        Assert.Equal(pending.Id, Assert.Single(published).EventId);
        notices.Verify(x => x.MarkPublishedAsync(pending.Id, It.IsAny<Instant>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Una copropiedad que falla no impide avisar a las demás, pero el job termina en error para que se vea en Hangfire.
    /// </summary>
    [Fact]
    public async Task RunAsync_OneTenantFails_NotifiesTheOthersAndThenFails()
    {
        // Arrange
        var order = TestOrders.PaidFrom(Instant.FromUtc(2027, 3, 1, 15, 0));
        orders.Setup(x => x.FindAllPaidAsync(It.IsAny<CancellationToken>())).ReturnsAsync([order]);
        notices.SetupSequence(x => x.CreateIfAbsentAsync(It.IsAny<SubscriptionNoticeAggregate>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Mongo is down"));

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => RunAt(MorningOf(order.PeriodEnd!.Value, 7)));

        // Assert
        Assert.Contains("1 tenant", exception.Message);
    }

    /// <summary>
    /// Una copropiedad dada de baja conserva sus órdenes durante la baja diferida (pendings/078), pero ya no se le avisa que
    /// renueve: no está entre las activas del directorio (pendings/735), y el calendario solo devuelve las activas.
    /// </summary>
    [Fact]
    public async Task RunAsync_TenantDeleted_DoesNotWarnIt()
    {
        // Arrange
        var order = TestOrders.PaidFrom(Instant.FromUtc(2027, 3, 1, 15, 0));
        orders.Setup(x => x.FindAllPaidAsync(It.IsAny<CancellationToken>())).ReturnsAsync([order]);
        tenants.Setup(x => x.GetActiveTenantsAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        clock.Setup(x => x.GetCurrentInstant()).Returns(MorningOf(order.PeriodEnd!.Value, 7));
        Due([]);

        // Act
        await Job().RunAsync(CancellationToken.None);

        // Assert
        Assert.Empty(published);
    }

    /// <summary>
    /// El aviso que quedó sin publicar de una copropiedad que después se dio de baja tampoco sale.
    /// </summary>
    [Fact]
    public async Task RunAsync_UnpublishedNoticeOfADeletedTenant_IsNotRepublished()
    {
        // Arrange
        var order = TestOrders.PaidFrom(Instant.FromUtc(2027, 3, 1, 15, 0));
        var subscription = Domain.ServiceDomain.SubscriptionTimeline.From([order])!;
        var pending = SubscriptionNoticeAggregate.Create(subscription, new Domain.ServiceDomain.ExpirationNotice(Domain.Enums.ExpirationStage.Upcoming, 7), MorningOf(order.PeriodEnd!.Value, 7), 15, Guid.Empty);
        notices.Setup(x => x.FindUnpublishedAsync(It.IsAny<CancellationToken>())).ReturnsAsync([pending]);
        orders.Setup(x => x.FindAllPaidAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        tenants.Setup(x => x.GetActiveTenantsAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);

        // Act
        await RunAt(MorningOf(order.PeriodEnd!.Value, 6));

        // Assert
        Assert.Empty(published);
    }
    /// <summary>
    /// La mañana del último día de gracia la licencia todavía no está en solo lectura (venció a las 10 a. m.): el aviso de
    /// que terminó la gracia no sale antes de que el middleware de licencias empiece a bloquear (pendings/737).
    /// </summary>
    [Fact]
    public async Task RunAsync_TheMorningOfTheLastGraceDay_DoesNotSayTheGraceEnded()
    {
        // Arrange
        var order = TestOrders.PaidFrom(Instant.FromUtc(2027, 3, 1, 15, 0));
        orders.Setup(x => x.FindAllPaidAsync(It.IsAny<CancellationToken>())).ReturnsAsync([order]);

        // Act
        await RunAt(MorningOf(order.PeriodEnd!.Value, -15));

        // Assert
        Assert.Empty(published);
    }

    /// <summary>
    /// La gracia del aviso es la de <c>Security:GraceDays</c> calculada con <c>LicenseStanding</c>, la misma del middleware:
    /// con 10 días, el aviso dice que termina 10 días después del vencimiento, a la misma hora.
    /// </summary>
    [Fact]
    public async Task RunAsync_WithTheGraceDaysOfSecurity_SendsTheGraceEndOfLicenseStanding()
    {
        // Arrange
        var order = TestOrders.PaidFrom(Instant.FromUtc(2027, 3, 1, 15, 0));
        orders.Setup(x => x.FindAllPaidAsync(It.IsAny<CancellationToken>())).ReturnsAsync([order]);

        // Act
        await RunAt(MorningOf(order.PeriodEnd!.Value, 0), graceDays: 10);

        // Assert
        Assert.Equal(CodeDesignPlus.Net.Security.Abstractions.Models.LicenseStanding.Evaluate(order.PeriodEnd!.Value, order.PeriodEnd!.Value, 10).GraceEndsAt, Assert.Single(published).GraceEndsAt);
    }

    /// <summary>
    /// Cada copropiedad se avisa a su hora local (pendings/791): la que no llegó a su hora no se evalúa, aunque tenga
    /// órdenes, y la que llegó se evalúa con su propio ahora local, no con el reloj de la corrida.
    /// </summary>
    [Fact]
    public async Task RunAsync_ATenantNotDueYet_IsNotWarned()
    {
        // Arrange
        var order = TestOrders.PaidFrom(Instant.FromUtc(2027, 3, 1, 15, 0));
        orders.Setup(x => x.FindAllPaidAsync(It.IsAny<CancellationToken>())).ReturnsAsync([order]);
        var now = MorningOf(order.PeriodEnd!.Value, 7);
        clock.Setup(x => x.GetCurrentInstant()).Returns(now);
        Due([], new TenantLocalNow(Guid.NewGuid(), now.InZone(Tijuana)));

        // Act
        await Job().RunAsync(CancellationToken.None);

        // Assert
        Assert.Empty(published);
    }

    [Fact]
    public async Task RunAsync_ADueTenant_IsEvaluatedWithItsOwnLocalNow()
    {
        // Arrange
        var order = TestOrders.PaidFrom(Instant.FromUtc(2027, 3, 1, 15, 0));
        orders.Setup(x => x.FindAllPaidAsync(It.IsAny<CancellationToken>())).ReturnsAsync([order]);
        clock.Setup(x => x.GetCurrentInstant()).Returns(MorningOf(order.PeriodEnd!.Value, 30));
        Due([], new TenantLocalNow(TestOrders.TenantId, MorningOf(order.PeriodEnd!.Value, 7).InZone(Bogota)));

        // Act
        await Job().RunAsync(CancellationToken.None);

        // Assert
        Assert.Equal(7, Assert.Single(published).DaysRemaining);
    }

    [Fact]
    public async Task RunAsync_TwoTenantsInDifferentZones_MarksBothDone()
    {
        // Arrange
        var order = TestOrders.PaidFrom(Instant.FromUtc(2027, 3, 1, 15, 0));
        orders.Setup(x => x.FindAllPaidAsync(It.IsAny<CancellationToken>())).ReturnsAsync([order]);
        var now = MorningOf(order.PeriodEnd!.Value, 7);
        var bogota = new TenantLocalNow(TestOrders.TenantId, now.InZone(Bogota));
        var tijuana = new TenantLocalNow(Guid.NewGuid(), now.InZone(Tijuana));
        clock.Setup(x => x.GetCurrentInstant()).Returns(now);
        Due([], bogota, tijuana);

        // Act
        await Job().RunAsync(CancellationToken.None);

        // Assert
        calendar.Verify(x => x.MarkDoneAsync(SubscriptionExpirationJob.Id, bogota, It.IsAny<CancellationToken>()), Times.Once);
        calendar.Verify(x => x.MarkDoneAsync(SubscriptionExpirationJob.Id, tijuana, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RunAsync_OneTenantFails_DoesNotMarkItButMarksTheOtherAndThenFails()
    {
        // Arrange
        var order = TestOrders.PaidFrom(Instant.FromUtc(2027, 3, 1, 15, 0));
        orders.Setup(x => x.FindAllPaidAsync(It.IsAny<CancellationToken>())).ReturnsAsync([order]);
        notices.Setup(x => x.CreateIfAbsentAsync(It.IsAny<SubscriptionNoticeAggregate>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("Mongo is down"));
        var now = MorningOf(order.PeriodEnd!.Value, 7);
        var bogota = new TenantLocalNow(TestOrders.TenantId, now.InZone(Bogota));
        var tijuana = new TenantLocalNow(Guid.NewGuid(), now.InZone(Tijuana));
        clock.Setup(x => x.GetCurrentInstant()).Returns(now);
        Due([], bogota, tijuana);

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() => Job().RunAsync(CancellationToken.None));

        // Assert
        calendar.Verify(x => x.MarkDoneAsync(SubscriptionExpirationJob.Id, bogota, It.IsAny<CancellationToken>()), Times.Never);
        calendar.Verify(x => x.MarkDoneAsync(SubscriptionExpirationJob.Id, tijuana, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RunAsync_ATenantWithoutZone_EvaluatesTheOthersAndThenFails()
    {
        // Arrange
        var order = TestOrders.PaidFrom(Instant.FromUtc(2027, 3, 1, 15, 0));
        orders.Setup(x => x.FindAllPaidAsync(It.IsAny<CancellationToken>())).ReturnsAsync([order]);
        var now = MorningOf(order.PeriodEnd!.Value, 7);
        clock.Setup(x => x.GetCurrentInstant()).Returns(now);
        Due([Guid.NewGuid()], new TenantLocalNow(TestOrders.TenantId, now.InZone(Bogota)));

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() => Job().RunAsync(CancellationToken.None));

        // Assert
        Assert.Single(published);
    }

    /// <summary>
    /// The record of a notice is written by the job, so its author is the system user and not an empty id (rule 64).
    /// </summary>
    [Fact]
    public async Task RunAsync_OnTheDayOfAStage_RecordsTheNoticeAsTheSystemUser()
    {
        // Arrange
        var order = TestOrders.PaidFrom(Instant.FromUtc(2027, 3, 1, 15, 0));
        orders.Setup(x => x.FindAllPaidAsync(It.IsAny<CancellationToken>())).ReturnsAsync([order]);
        SubscriptionNoticeAggregate? recorded = null;
        notices.Setup(x => x.CreateIfAbsentAsync(It.IsAny<SubscriptionNoticeAggregate>(), It.IsAny<CancellationToken>()))
            .Callback<SubscriptionNoticeAggregate, CancellationToken>((notice, _) => recorded = notice)
            .ReturnsAsync(true);

        // Act
        await RunAt(MorningOf(order.PeriodEnd!.Value, 7));

        // Assert
        Assert.Equal(SystemUser.Id, recorded!.CreatedBy);
    }
}
