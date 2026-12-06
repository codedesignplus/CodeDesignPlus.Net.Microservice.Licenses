using CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects;
using CodeDesignPlus.Net.gRpc.Clients.Abstractions;
using CodeDesignPlus.Net.gRpc.Clients.Services.Payment;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Order.DataTransferObjects;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Order.Services;
using CodeDesignPlus.Net.ValueObjects.Financial;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Options;
using Microsoft.Extensions.Options;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.Order.Commands.PayOrder;

public class PayOrderCommandHandler(
    ILicenseRepository repository,
    IUserContext user,
    IPubSub pubsub,
    IMapper mapper,
    IPaymentGrpc paymentGrpc,
    ITenantGrpc tenantGrpc,
    IOrderRepository orders,
    IOptions<OnlinePaymentOptions> onlinePayment,
    IPackageRepository packages,
    IOptions<TenantDocumentOptions> tenantDocument
) : ICommandHandler<PayOrderCommand, PaymentResponse>
{
    public const string MODULE = "Licenses";

    public async ValueTask<PaymentResponse> Handle(PayOrderCommand request, CancellationToken cancellationToken)
    {
        ApplicationGuard.IsNull(request, Errors.InvalidRequest);

        // Ya guardada por un envío anterior del mismo checkout: el reintento recibe la misma respuesta del cobro y no se cobra
        // otra vez (pendings/589, regla 66). Antes respondía «ya existe», y la pantalla no sabía qué pasó con el pago. La orden
        // es de quien la creó: otro usuario con ese id sigue recibiendo «ya existe».
        var stored = await orders.FindAsync<OrderAggregate>(request.Id, cancellationToken);

        if (stored is not null)
        {
            ApplicationGuard.IsTrue(stored.CreatedBy != user.IdUser, Errors.OrderAlreadyExists);

            return ResponseOf(stored);
        }

        // El documento de la copropiedad es con el que va a facturar: si su tipo lleva dígito de verificación, viene con guion
        // y con su dígito. Se rechaza aquí, antes de crear la orden y de iniciar el cobro: ms-tenants exige lo mismo al
        // crearla, y no puede quedar un pago hecho de una copropiedad que luego no se puede crear (pendings/744).
        tenantDocument.Value.ToRules().Ensure(request.TenantDetail?.TypeDocument?.Code, request.TenantDetail?.NumberDocument);

        var licenseAggregate = await repository.FindAsync<LicenseAggregate>(request.License.Id, cancellationToken);
        ApplicationGuard.IsNull(licenseAggregate, Errors.LicenseNotFound);

        // Una licencia retirada de la venta no se compra, aunque alguien conserve su id (plan 056 de pendings/).
        ApplicationGuard.IsFalse(licenseAggregate.IsActive, Errors.LicenseIsNotActive);

        // Una licencia privada (a medida) no se compra: se le ofrece a una copropiedad que ya existe y la paga con el cambio
        // de licencia (pendings/464).
        ApplicationGuard.IsFalse(licenseAggregate.IsForSale, Errors.LicenseIsNotForSale);

        var existTenant = await tenantGrpc.ExistTenantAsync(request.TenantDetail.Id, cancellationToken);
        ApplicationGuard.IsTrue(existTenant, Errors.TenantAlreadyExists);

        var price = licenseAggregate.Prices.FirstOrDefault(x => x.BillingType == request.License.BillingType);
        ApplicationGuard.IsNull(price, Errors.PriceNotFoundBecauseBillingTypeIsNotAvailableInTheLicense);

        var buyer = Net.ValueObjects.User.Buyer.Create(user.IdUser, request.Buyer.Name, request.Buyer.Phone, request.Buyer.Email, request.Buyer.TypeDocument, request.Buyer.Document, request.Buyer.ShippingAddress);

        var license = Domain.ValueObjects.License.Create(
            licenseAggregate.Id,
            licenseAggregate.Name,
            price.Total,
            price.Tax,
            price.SubTotal,
            price.BillingType,
            price.BillingModel,
            licenseAggregate.Description,
            licenseAggregate.ShortDescription,
            licenseAggregate.Icon,
            licenseAggregate.TermsOfService,
            licenseAggregate.IsPopular,
            licenseAggregate.ShowInLandingPage,
            licenseAggregate.Attributes,
            licenseAggregate.Modules.Select(m => new Domain.ValueObjects.LicenseModule(m.Id, m.Name, m.Description)).ToList()
        ).WithBillingTerms(price, licenseAggregate.InvoiceConcept);

        // Los paquetes van en la misma orden y el mismo pago que la licencia; en la landing solo los que están a la venta
        // (pendings/739).
        var quotes = await Package.Services.PackageSelections.QuoteAsync(packages, request.Packages, price.Total.Currency, x => x.IsForSale, Errors.PackageIsNotForSale, cancellationToken);

        var order = OrderAggregate.Create(request.Id, Guid.NewGuid(), license, buyer, request.TenantDetail, user.IdUser, [.. quotes.Select(x => x.ToLine(Guid.NewGuid(), null))]);

        order.RecordAcceptedTerms(request.AcceptedTermsVersion);

        // Dos envíos que llegan a la vez pasan los dos la comprobación de arriba; el segundo choca contra el id y no cobra ni
        // publica: devuelve lo que haya guardado el primero.
        if (!await orders.CreateIfAbsentAsync(order, cancellationToken))
            return ResponseOf(await orders.FindAsync<OrderAggregate>(order.Id, cancellationToken) ?? order);

        var responseGrpc = await PayLicenseAsync(order, licenseAggregate, request.TenantDetail.Location.Country.Currency, cancellationToken);

        var paymentResponse = mapper.Map<PaymentResponse>(responseGrpc);

        paymentResponse.Id = order.Id;

        // Para devolverlo igual a un reintento del mismo checkout (pendings/589).
        await orders.RecordInitiatedPaymentAsync(order.Id, new InitiatedPayment(paymentResponse.Success, (int)paymentResponse.NextAction, paymentResponse.RedirectUrl, paymentResponse.Metadata ?? []), cancellationToken);

        await pubsub.PublishAsync(order.GetAndClearEvents(), cancellationToken);

        return paymentResponse;
    }

    private static PaymentResponse ResponseOf(OrderAggregate order) => PaymentResponses.Of(order);

    private async Task<InitiatePaymentResponse> PayLicenseAsync(OrderAggregate order, LicenseAggregate license, Currency tenantCurrency, CancellationToken cancellationToken)
    {
        var payRequest = mapper.Map<InitiatePaymentRequest>(order);

        payRequest.Id = order.PaymentId.ToString();
        payRequest.ReferenceId = order.Id.ToString();

        payRequest.Module = MODULE;

        // The license is sold by the platform, not by the tenant being created: it is charged to the platform's own
        // merchant account (pendings/660, D7 bis). The provider and the payment method are not chosen here: ms-payments
        // resolves the provider and the buyer picks the method on the provider's hosted page.
        payRequest.PlatformAccount = true;
        payRequest.ReturnUrl = onlinePayment.Value.ReturnUrl;

        var isCorrectCurrency = order.License.Total.Currency == tenantCurrency.Code;
        ApplicationGuard.IsFalse(isCorrectCurrency, Errors.InvalidCurrency);

        var price = license.Prices.FirstOrDefault(x => 
            x.BillingType == order.License.BillingType && 
            x.BillingModel == order.License.BillingModel && 
            x.Total == order.License.Total);

        ApplicationGuard.IsNull(price, Errors.PriceInvalid);

        // La orden entera: la licencia y sus paquetes (pendings/739).
        payRequest.SubTotal = new Amount
        {
            Currency = order.SubTotal.Currency,
            Value = order.SubTotal.Amount
        };

        payRequest.Tax = new Amount
        {
            Currency = order.Tax.Currency,
            Value = order.Tax.Amount
        };

        payRequest.Total = new Amount
        {
            Currency = order.Total.Currency,
            Value = order.Total.Amount
        };

        payRequest.Description = Services.PaymentDescription.For(order);

        return await paymentGrpc.InitiatePaymentAsync(payRequest, cancellationToken);
    }
}