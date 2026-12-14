using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ServiceDomain;
using CodeDesignPlus.Net.ValueObjects.Location;
using CodeDesignPlus.Net.ValueObjects.User;
using Tenant = CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects.Tenant;
using static CodeDesignPlus.Net.Microservice.Licenses.Domain.Test.Subscriptions.SubscriptionOrders;

namespace CodeDesignPlus.Net.Microservice.Licenses.Domain.Test.Subscriptions;

/// <summary>
/// La suscripción armada con las órdenes pagadas (pendings/735): hasta cuándo está pagada, cuántos días faltan en el
/// calendario de la copropiedad y en qué estado está.
/// </summary>
public class SubscriptionTimelineTest
{
    private const int Window = 30;
    private const int Grace = 15;

    /// <summary>
    /// Mensual es un mes de calendario: un periodo que empieza el 31 de enero termina el 28 de febrero.
    /// </summary>
    [Fact]
    public void BillingPeriod_Monthly_EndsOneCalendarMonthLater()
    {
        // Act
        var end = BillingPeriod.End(Instant.FromUtc(2027, 1, 31, 15, 0), BillingType.Monthly, DateTimeZoneProviders.Tzdb["America/Bogota"]);

        // Assert
        Assert.Equal(Instant.FromUtc(2027, 2, 28, 15, 0), end);
    }

    /// <summary>
    /// El mes se cuenta en el reloj de la copropiedad (pendings/793): una compra a las 22:00 del 30 de enero en Bogotá ya es
    /// el 31 en UTC, y sumando allí vencía el 27 de febrero a las 22:00 en vez del 28.
    /// </summary>
    [Fact]
    public void BillingPeriod_MonthlyBoughtAtNightInBogota_EndsTheSameDayOfTheNextLocalMonth()
    {
        // Act
        var end = BillingPeriod.End(Bogota(2027, 1, 30, 22), BillingType.Monthly, DateTimeZoneProviders.Tzdb["America/Bogota"]);

        // Assert
        Assert.Equal(Bogota(2027, 2, 28, 22), end);
    }

    /// <summary>
    /// Lo mismo en Tijuana (UTC-8): la compra de las 22:00 del 30 de enero vence el 28 de febrero a las 22:00 de allá.
    /// </summary>
    [Fact]
    public void BillingPeriod_MonthlyBoughtAtNightInTijuana_EndsTheSameDayOfTheNextLocalMonth()
    {
        // Arrange
        var tijuana = DateTimeZoneProviders.Tzdb["America/Tijuana"];

        // Act
        var end = BillingPeriod.End(new LocalDateTime(2027, 1, 30, 22, 0).InZoneStrictly(tijuana).ToInstant(), BillingType.Monthly, tijuana);

        // Assert
        Assert.Equal(new LocalDateTime(2027, 2, 28, 22, 0).InZoneStrictly(tijuana).ToInstant(), end);
    }

    /// <summary>
    /// Un mes que cruza el cambio al horario de verano de Tijuana sigue terminando a la misma hora de pared: el periodo
    /// dura una hora menos, no vence una hora tarde.
    /// </summary>
    [Fact]
    public void BillingPeriod_MonthlyAcrossDaylightSavingInTijuana_KeepsTheWallClockHour()
    {
        // Arrange
        var tijuana = DateTimeZoneProviders.Tzdb["America/Tijuana"];

        // Act
        var end = BillingPeriod.End(new LocalDateTime(2027, 3, 10, 20, 0).InZoneStrictly(tijuana).ToInstant(), BillingType.Monthly, tijuana);

        // Assert
        Assert.Equal(new LocalDateTime(2027, 4, 10, 20, 0).InZoneStrictly(tijuana).ToInstant(), end);
    }

    /// <summary>
    /// La orden pagada toma la zona de su copropiedad: pagada a las 22:00 del 30 de enero en Bogotá, vence el 28 de febrero.
    /// </summary>
    [Fact]
    public void SetPaymentStatus_PaidAtNightInBogota_EndsOnTheLocalDayOfTheNextMonth()
    {
        // Act
        var order = Paid(Bogota(2027, 1, 30, 22));

        // Assert
        Assert.Equal(Bogota(2027, 2, 28, 22), order.PeriodEnd);
    }

    /// <summary>
    /// Una renovación pagada por adelantado alarga la suscripción: está pagada hasta el fin de la renovación, desde el
    /// inicio del primer periodo.
    /// </summary>
    [Fact]
    public void PaidThrough_WithARenewalPaidInAdvance_IsTheEndOfTheRenewal()
    {
        // Arrange
        var current = Paid(Bogota(2027, 3, 1, 10));
        var renewal = PaidRenewal(current.PeriodEnd!.Value);

        // Act
        var subscription = SubscriptionTimeline.From([renewal, current])!;

        // Assert
        Assert.Equal((renewal.PeriodEnd!.Value, current.PeriodStart!.Value), (subscription.PaidThrough, subscription.CoverageStart));
    }

    /// <summary>
    /// Una orden inactiva (acreditada por un cambio) o sin pagar no cuenta.
    /// </summary>
    [Fact]
    public void From_WithoutPaidOrders_IsNull()
    {
        // Arrange
        var unpaid = OrdenDePrueba.Nueva();

        // Act
        var subscription = SubscriptionTimeline.From([unpaid]);

        // Assert
        Assert.Null(subscription);
    }

    /// <summary>
    /// Los días se cuentan en el calendario de Bogotá: a las 8 p. m. del 27 de marzo en Bogotá ya es 28 en UTC, pero para
    /// la copropiedad falta un día para el vencimiento del 28.
    /// </summary>
    [Fact]
    public void DaysRemaining_LateInTheEveningInBogota_CountsTheLocalDay()
    {
        // Arrange
        var subscription = SubscriptionTimeline.From([Paid(Bogota(2027, 2, 28, 10))])!;

        // Act
        var days = subscription.DaysRemaining(Bogota(2027, 3, 27, 20));

        // Assert
        Assert.Equal(1, days);
    }

    [Theory]
    [InlineData(31, SubscriptionStatus.Active)]
    [InlineData(30, SubscriptionStatus.Expiring)]
    [InlineData(1, SubscriptionStatus.Expiring)]
    public void StatusAt_BeforeTheEnd_IsActiveOrExpiringByTheWindow(int daysBefore, SubscriptionStatus expected)
    {
        // Arrange
        var subscription = SubscriptionTimeline.From([Paid(Bogota(2027, 3, 1, 10), license: Annual())])!;
        var now = subscription.PaidThrough.Minus(Duration.FromDays(daysBefore));

        // Act
        var status = subscription.StatusAt(now, Window, Grace);

        // Assert
        Assert.Equal(expected, status);
    }

    /// <summary>
    /// Con el mismo cálculo que el middleware de licencias (pendings/737): en el instante del vencimiento todavía está
    /// vigente, un segundo después en gracia, en gracia hasta el último instante de los días de gracia y vencida después.
    /// </summary>
    [Theory]
    [InlineData(0, SubscriptionStatus.Expiring)]
    [InlineData(1, SubscriptionStatus.Grace)]
    [InlineData(14 * 86_400, SubscriptionStatus.Grace)]
    [InlineData(15 * 86_400, SubscriptionStatus.Grace)]
    [InlineData(15 * 86_400 + 1, SubscriptionStatus.Expired)]
    public void StatusAt_AfterTheEnd_FollowsTheLicenseStanding(int secondsAfter, SubscriptionStatus expected)
    {
        // Arrange
        var subscription = SubscriptionTimeline.From([Paid(Bogota(2027, 3, 1, 10))])!;
        var now = subscription.PaidThrough.Plus(Duration.FromSeconds(secondsAfter));

        // Act
        var status = subscription.StatusAt(now, Window, Grace);

        // Assert
        Assert.Equal(expected, status);
    }

    /// <summary>
    /// La gracia termina donde dice <c>LicenseStanding</c> del SDK, no en un cálculo propio.
    /// </summary>
    [Fact]
    public void GraceEndsAt_IsTheOneOfTheLicenseStanding()
    {
        // Arrange
        var subscription = SubscriptionTimeline.From([Paid(Bogota(2027, 3, 1, 10))])!;

        // Act
        var graceEndsAt = subscription.GraceEndsAt(Grace);

        // Assert
        Assert.Equal(CodeDesignPlus.Net.Security.Abstractions.Models.LicenseStanding.Evaluate(subscription.PaidThrough, subscription.PaidThrough, Grace).GraceEndsAt, graceEndsAt);
    }

    /// <summary>
    /// La zona es la de la ciudad de la copropiedad.
    /// </summary>
    [Fact]
    public void ZoneOf_CityWithZone_IsTheZoneOfTheCity()
    {
        // Act
        var zone = SubscriptionTimeline.ZoneOf(TenantIn(cityZone: "America/Mexico_City", countryZone: "America/Bogota"));

        // Assert
        Assert.Equal("America/Mexico_City", zone.Id);
    }

    /// <summary>
    /// Si la ciudad no tiene zona, es la del país.
    /// </summary>
    [Fact]
    public void ZoneOf_CityWithoutZone_IsTheZoneOfTheCountry()
    {
        // Act
        var zone = SubscriptionTimeline.ZoneOf(TenantIn(cityZone: "", countryZone: "America/Bogota"));

        // Assert
        Assert.Equal("America/Bogota", zone.Id);
    }

    /// <summary>
    /// Si la zona de la ciudad no es reconocible, es la del país.
    /// </summary>
    [Fact]
    public void ZoneOf_CityWithAnUnknownZone_IsTheZoneOfTheCountry()
    {
        // Act
        var zone = SubscriptionTimeline.ZoneOf(TenantIn(cityZone: "Not/AZone", countryZone: "America/Bogota"));

        // Assert
        Assert.Equal("America/Bogota", zone.Id);
    }

    /// <summary>
    /// Sin una zona reconocible ni en la ciudad ni en el país no se cae a UTC: se falla con su propio error (regla 80,
    /// pendings/785).
    /// </summary>
    [Theory]
    [InlineData("Not/AZone", "Not/AZone")]
    [InlineData("", "Not/AZone")]
    public void ZoneOf_WithoutARecognizableZone_ThrowsTenantTimeZoneNotResolved(string cityZone, string countryZone)
    {
        // Act
        var exception = Assert.Throws<CodeDesignPlusException>(() => SubscriptionTimeline.ZoneOf(TenantIn(cityZone, countryZone)));

        // Assert
        Assert.Equal(Errors.TenantTimeZoneNotResolved.Code, exception.Code);
    }

    private static Tenant TenantIn(string cityZone, string countryZone)
    {
        var location = OrdenDePrueba.Ubicacion();
        var country = Country.Create(location.Country.Id, location.Country.Name, location.Country.Alpha2, location.Country.Alpha3, location.Country.Code, location.Country.PhoneCode, countryZone, location.Country.Currency);
        var city = City.Create(location.City.Id, location.City.Name, cityZone);

        return Tenant.Create(
            OrdenDePrueba.TenantId, "Conjunto Malpelo", null,
            TypeDocument.Create("NIT", "Numero de Identificacion Tributaria"),
            "900123456", "+573001234567", "admin@malpelo.com",
            Location.Create(country, location.State, city, location.Locality, location.Neighborhood, location.Address, location.PostalCode));
    }

    private static ValueObjects.License Annual() => ValueObjects.License.Create(
        Guid.NewGuid(), "Esencial", Money.FromLong(100, "COP"), Money.FromLong(0, "COP"), Money.FromLong(100, "COP"),
        BillingType.Annually, BillingModel.FlatRate, "Plan", "Plan", ValueObjects.Icon.Create("solar:home-2-linear", "#2563eb"), "Terms", false, true, [], []);
}
