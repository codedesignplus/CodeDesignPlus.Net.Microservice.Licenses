using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;

namespace CodeDesignPlus.Net.Microservice.Licenses.Domain.ServiceDomain;

/// <summary>
/// El periodo que paga una orden según la periodicidad de su precio (pendings/735).
/// </summary>
/// <remarks>
/// Mensual es un mes de calendario y anual, un año de calendario: es lo que significa la periodicidad, no un plazo que se
/// configure. Antes se sumaban 30 o 365 días, así que un periodo de febrero duraba más que el mes y uno de un año bisiesto
/// se quedaba un día corto.
/// <para>
/// El mes se suma en el reloj de la copropiedad, no en el de UTC (pendings/793): una compra a las 22:00 del 30 de enero en
/// Bogotá es el 31 de enero en UTC, y sumando allí vencía el 27 de febrero a las 22:00 en vez del 28.
/// </para>
/// </remarks>
public static class BillingPeriod
{
    /// <summary>
    /// El fin del periodo que empieza en <paramref name="start"/>.
    /// </summary>
    /// <param name="start">El inicio del periodo.</param>
    /// <param name="billingType">La periodicidad del precio.</param>
    /// <param name="zone">La zona de la copropiedad, en cuyo calendario se cuenta el mes o el año.</param>
    /// <returns>El instante en que termina el periodo.</returns>
    /// <exception cref="CodeDesignPlus.Net.Exceptions.CodeDesignPlusException">Si la periodicidad no define un periodo.</exception>
    public static Instant End(Instant start, BillingType billingType, DateTimeZone zone)
    {
        DomainGuard.IsTrue(billingType == BillingType.None, Errors.BillingTypeHasNoPeriod);

        var local = start.InZone(zone).LocalDateTime;

        var end = billingType == BillingType.Monthly
            ? local.PlusMonths(1)
            : local.PlusYears(1);

        // Leniently: si la hora de pared cae en un salto de horario de verano, se corre al primer instante válido.
        return end.InZoneLeniently(zone).ToInstant();
    }
}
