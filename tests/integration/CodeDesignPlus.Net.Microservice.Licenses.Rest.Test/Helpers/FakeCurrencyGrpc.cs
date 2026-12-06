using CodeDesignPlus.Net.gRpc.Clients.Abstractions;
using CodeDesignPlus.Net.gRpc.Clients.Services.Currencies;

namespace CodeDesignPlus.Net.Microservice.Licenses.Rest.Test.Helpers;

/// <summary>
/// Stands in for ms-locations in the test host: the license handlers ask it for the decimal digits of each price's
/// currency, and the docker-compose stack of these tests does not run that service.
/// </summary>
public sealed class FakeCurrencyGrpc : ICurrencyGrpc
{
    private static readonly Currency Usd = Currency.Create(Guid.Parse("8f1c2a3e-0b7d-4e55-9a10-3c2b1d4e5f60"), "United States Dollar", "USD", "$", 2, 840);

    public Task<Currency> GetCurrencyAsync(GetCurrencyRequest request, CancellationToken cancellationToken) => Task.FromResult(Usd);

    public Task<Currency> GetCurrencyAsync(Guid? id = null, string code = null!, int? numericCode = null, string name = null!, CancellationToken cancellationToken = default) => Task.FromResult(Usd);
}
