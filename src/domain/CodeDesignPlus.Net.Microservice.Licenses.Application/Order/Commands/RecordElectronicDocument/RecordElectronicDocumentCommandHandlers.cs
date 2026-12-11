using CodeDesignPlus.Net.gRpc.Clients.Abstractions;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Options;
using CodeDesignPlus.Net.Microservice.Licenses.Application.Order.Services;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects;
using Microsoft.Extensions.Options;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.Order.Commands.RecordElectronicDocument;

/// <summary>
/// Finds the order of an electronic document by its reference and the document in it by its id (pendings/661).
/// </summary>
/// <remarks>
/// ms-electronicinvoicing publishes the events of every issuer on the same topic, and the platform's documents carry its
/// reserved tenant, not the copropiedad's: the reference is what says whether the document is of an order of this
/// service, and the id which of its documents it is. Anything else is another caller's document and is ignored.
/// </remarks>
internal static class OrderDocuments
{
    /// <summary>
    /// The order and its document, or nothing when the document is not of an order of this service.
    /// </summary>
    public static async Task<(OrderAggregate Order, OrderElectronicDocument Document)?> FindAsync(IOrderRepository orders, PlatformInvoicingOptions options, Guid documentId, string reference, ILogger logger, CancellationToken cancellationToken)
    {
        var orderId = PlatformInvoice.OrderIdOf(options, reference);

        if (orderId is null)
        {
            return null;
        }

        var order = await orders.FindAsync<OrderAggregate>(orderId.Value, cancellationToken);
        var document = order?.ElectronicDocumentOf(documentId);

        if (order is null || document is null)
        {
            logger.LogWarning("Electronic document {DocumentId} with reference {Reference} is not of any order: it is ignored.", documentId, reference);

            return null;
        }

        return (order, document);
    }
}

/// <summary>
/// Keeps on the order the number, CUFE and files of its validated document and, when it is the invoice, sends the email of
/// the purchase that waited for it (pendings/661, step 4).
/// </summary>
/// <param name="orders">The repository of orders.</param>
/// <param name="purchaseEmails">The email of the purchase.</param>
/// <param name="options">How the platform invoices.</param>
/// <param name="logger">The logger.</param>
public class RecordElectronicDocumentValidatedCommandHandler(IOrderRepository orders, IPurchaseEmails purchaseEmails, IOptions<PlatformInvoicingOptions> options, ILogger<RecordElectronicDocumentValidatedCommandHandler> logger) : ICommandHandler<RecordElectronicDocumentValidatedCommand>
{
    /// <inheritdoc/>
    public async ValueTask<Unit> Handle(RecordElectronicDocumentValidatedCommand request, CancellationToken cancellationToken)
    {
        ApplicationGuard.IsNull(request, Errors.InvalidRequest);

        var found = await OrderDocuments.FindAsync(orders, options.Value, request.DocumentId, request.Reference, logger, cancellationToken);

        if (found is not { } match)
        {
            return Unit.Value;
        }

        var validated = match.Document.Validate(request.Prefix, request.Consecutive, request.Cufe, request.IssueDate, request.ValidatedAt, request.Xml, request.Pdf, request.AttachedDocument);

        if (await orders.RecordElectronicDocumentAsync(match.Order.Id, validated, cancellationToken))
        {
            logger.LogInformation("Electronic document {Number} ({DocumentId}) of order {OrderId} was validated.", validated.Number, validated.DocumentId, match.Order.Id);
        }

        // Also on a redelivery: if the email failed the first time, the message is retried for it.
        if (validated.CorrectedOrderId is null)
        {
            await purchaseEmails.SendDueAsync(match.Order.Id, cancellationToken);
        }

        return Unit.Value;
    }
}

/// <summary>
/// Keeps on the order the files ms-electronicinvoicing kept after validating its document and, when it is the invoice,
/// sends the email that waited for them (pendings/661, step 4).
/// </summary>
/// <param name="orders">The repository of orders.</param>
/// <param name="purchaseEmails">The email of the purchase.</param>
/// <param name="options">How the platform invoices.</param>
/// <param name="logger">The logger.</param>
public class RecordElectronicDocumentFilesCommandHandler(IOrderRepository orders, IPurchaseEmails purchaseEmails, IOptions<PlatformInvoicingOptions> options, ILogger<RecordElectronicDocumentFilesCommandHandler> logger) : ICommandHandler<RecordElectronicDocumentFilesCommand>
{
    /// <inheritdoc/>
    public async ValueTask<Unit> Handle(RecordElectronicDocumentFilesCommand request, CancellationToken cancellationToken)
    {
        ApplicationGuard.IsNull(request, Errors.InvalidRequest);

        var found = await OrderDocuments.FindAsync(orders, options.Value, request.DocumentId, request.Reference, logger, cancellationToken);

        if (found is not { } match)
        {
            return Unit.Value;
        }

        if (match.Document.State != Domain.Enums.ElectronicDocumentState.Validated)
        {
            // The files are announced after the validation, and the bus may deliver them first: retry the message.
            throw new InvalidOperationException($"The electronic document {request.DocumentId} of order {match.Order.Id} is not validated yet: its files wait for it.");
        }

        var kept = match.Document.KeepFiles(request.Xml, request.AttachedDocument, request.Pdf, request.KeptAt);

        if (await orders.RecordElectronicDocumentFilesAsync(match.Order.Id, kept, cancellationToken))
        {
            logger.LogInformation("The files of electronic document {Number} ({DocumentId}) of order {OrderId} were kept.", kept.Number, kept.DocumentId, match.Order.Id);
        }

        if (kept.CorrectedOrderId is null)
        {
            await purchaseEmails.SendDueAsync(match.Order.Id, cancellationToken);
        }

        return Unit.Value;
    }
}

/// <summary>
/// Keeps on the order why its document was rejected and tells the platform administrator, who corrects it and sends it
/// again (rule 55). The purchase is not undone: the copropiedad already has its license.
/// </summary>
/// <param name="orders">The repository of orders.</param>
/// <param name="inbox">The inbox.</param>
/// <param name="purchaseEmails">The email of the purchase.</param>
/// <param name="options">How the platform invoices.</param>
/// <param name="notices">To whom the platform notices go.</param>
/// <param name="logger">The logger.</param>
/// <remarks>
/// A rejected invoice does not hold the email of the purchase: it goes with the receipt alone, and the invoice follows in its
/// own email if it is corrected and validated (pendings/661, step 4).
/// </remarks>
public class RecordElectronicDocumentRejectedCommandHandler(IOrderRepository orders, IInboxGrpc inbox, IPurchaseEmails purchaseEmails, IOptions<PlatformInvoicingOptions> options, IOptions<PlatformNoticeOptions> notices, ILogger<RecordElectronicDocumentRejectedCommandHandler> logger) : ICommandHandler<RecordElectronicDocumentRejectedCommand>
{
    /// <inheritdoc/>
    public async ValueTask<Unit> Handle(RecordElectronicDocumentRejectedCommand request, CancellationToken cancellationToken)
    {
        ApplicationGuard.IsNull(request, Errors.InvalidRequest);

        var found = await OrderDocuments.FindAsync(orders, options.Value, request.DocumentId, request.Reference, logger, cancellationToken);

        if (found is not { } match)
        {
            return Unit.Value;
        }

        var rejected = match.Document.Reject(request.Prefix, request.Consecutive, request.Reasons, request.RejectedAt);

        // A late rejection of a document already validated changes nothing and tells nobody.
        if (!await orders.RecordElectronicDocumentAsync(match.Order.Id, rejected, cancellationToken))
        {
            return Unit.Value;
        }

        if (rejected.CorrectedOrderId is null)
        {
            await purchaseEmails.SendDueAsync(match.Order.Id, cancellationToken);
        }

        logger.LogWarning("Electronic document {DocumentId} of order {OrderId} was rejected: {Reasons}", rejected.DocumentId, match.Order.Id, string.Join("; ", rejected.Reasons));

        var role = notices.Value.PlatformAdministratorRole;

        // Without the role the notice would reach nobody: fail so the message is retried and it shows in the log.
        if (role == Guid.Empty)
        {
            throw new InvalidOperationException($"'{PlatformNoticeOptions.Section}:{nameof(PlatformNoticeOptions.PlatformAdministratorRole)}' is not configured: the rejected document {rejected.DocumentId} of order {match.Order.Id} cannot be notified.");
        }

        var order = match.Order;
        var isCreditNote = rejected.CorrectedOrderId is not null;
        var payload = new { orderId = order.Id, documentId = rejected.DocumentId, tenantId = order.TenantDetail.Id, tenantName = order.TenantDetail.Name, origin = request.ByTaxAuthority ? "dian" : "provider", reasons = rejected.Reasons, rejectedAt = request.RejectedAt };

        await inbox.NotifyRolesAsync([role.ToString()], PlatformNotificationKinds.LicenseInvoiceRejected, ElectronicInvoiceText.RejectedTitle, ElectronicInvoiceText.Rejected(order.TenantDetail.Name, isCreditNote, request.ByTaxAuthority, rejected.Reasons), OrderNotAppliedText.Module, order.Id.ToString(), payload, Guid.Empty, SystemUser.Id, request.RejectedAt.ToDateTimeOffset(), NotificationIds.For(request.EventId, PlatformNotificationKinds.LicenseInvoiceRejected), cancellationToken);

        return Unit.Value;
    }
}

/// <summary>
/// Keeps on the order that ms-electronicinvoicing gave up keeping the files of its validated document, sends the email of the
/// purchase that waited for the invoice with the receipt alone, and tells the platform administrator to retry the document
/// (pendings/661, rule 55). When the files are kept after the retry, the invoice goes in its own email.
/// </summary>
/// <param name="orders">The repository of orders.</param>
/// <param name="inbox">The inbox.</param>
/// <param name="purchaseEmails">The email of the purchase.</param>
/// <param name="options">How the platform invoices.</param>
/// <param name="notices">To whom the platform notices go.</param>
/// <param name="logger">The logger.</param>
/// <remarks>
/// The invoice is not sent with what was kept: without its XML, its attached document and its graphic representation it is
/// not an electronic invoice the buyer can receive. ms-electronicinvoicing gives up while any of the three is missing.
/// </remarks>
public class RecordElectronicDocumentFilesStalledCommandHandler(IOrderRepository orders, IInboxGrpc inbox, IPurchaseEmails purchaseEmails, IOptions<PlatformInvoicingOptions> options, IOptions<PlatformNoticeOptions> notices, ILogger<RecordElectronicDocumentFilesStalledCommandHandler> logger) : ICommandHandler<RecordElectronicDocumentFilesStalledCommand>
{
    /// <inheritdoc/>
    public async ValueTask<Unit> Handle(RecordElectronicDocumentFilesStalledCommand request, CancellationToken cancellationToken)
    {
        ApplicationGuard.IsNull(request, Errors.InvalidRequest);

        var found = await OrderDocuments.FindAsync(orders, options.Value, request.DocumentId, request.Reference, logger, cancellationToken);

        if (found is not { } match)
        {
            return Unit.Value;
        }

        if (match.Document.State != Domain.Enums.ElectronicDocumentState.Validated)
        {
            // It is announced after the validation, and the bus may deliver it first: retry the message.
            throw new InvalidOperationException($"The electronic document {request.DocumentId} of order {match.Order.Id} is not validated yet: its stalled files wait for it.");
        }

        var stalled = match.Document.StallFiles(request.StalledAt);

        // The files were kept after a retry that the bus delivered first: nothing is missing and nobody is told.
        if (stalled.FilesStalledAt is null)
        {
            logger.LogInformation("The files of electronic document {DocumentId} of order {OrderId} are already kept: their stall is old news.", request.DocumentId, match.Order.Id);

            return Unit.Value;
        }

        if (await orders.RecordElectronicDocumentFilesAsync(match.Order.Id, stalled, cancellationToken))
        {
            logger.LogWarning("The files of electronic document {Number} ({DocumentId}) of order {OrderId} could not be kept after {Attempts} attempts.", stalled.Number, stalled.DocumentId, match.Order.Id, request.Attempts);
        }

        if (stalled.CorrectedOrderId is null)
        {
            await purchaseEmails.SendDueAsync(match.Order.Id, cancellationToken);
        }

        var role = notices.Value.PlatformAdministratorRole;

        // Without the role the notice would reach nobody: fail so the message is retried and it shows in the log.
        if (role == Guid.Empty)
        {
            throw new InvalidOperationException($"'{PlatformNoticeOptions.Section}:{nameof(PlatformNoticeOptions.PlatformAdministratorRole)}' is not configured: the stalled files of document {stalled.DocumentId} of order {match.Order.Id} cannot be notified.");
        }

        var order = match.Order;
        var isCreditNote = stalled.CorrectedOrderId is not null;
        var payload = new { orderId = order.Id, documentId = stalled.DocumentId, tenantId = order.TenantDetail.Id, tenantName = order.TenantDetail.Name, number = stalled.Number, attempts = request.Attempts, stalledAt = request.StalledAt };

        // The same kind as a rejection: an invoice of an order to look at, on the screen of the order.
        await inbox.NotifyRolesAsync([role.ToString()], PlatformNotificationKinds.LicenseInvoiceRejected, ElectronicInvoiceText.FilesStalledTitle, ElectronicInvoiceText.FilesStalled(order.TenantDetail.Name, isCreditNote, stalled.Number, request.Attempts), OrderNotAppliedText.Module, order.Id.ToString(), payload, Guid.Empty, SystemUser.Id, request.StalledAt.ToDateTimeOffset(), NotificationIds.For(request.EventId, PlatformNotificationKinds.LicenseInvoiceRejected), cancellationToken);

        return Unit.Value;
    }
}
