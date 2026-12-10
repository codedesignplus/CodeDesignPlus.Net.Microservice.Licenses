namespace CodeDesignPlus.Net.Microservice.Licenses.Application.Order.Services;

/// <summary>
/// What the platform administrator reads when an electronic document of an order needs a person (Kappali pendings/661):
/// the invoice or the credit note was rejected, or the credit note could not be issued.
/// </summary>
/// <remarks>
/// The notices are in Spanish, as the rest of the notices of this service: the bell does not translate them.
/// </remarks>
public static class ElectronicInvoiceText
{
    /// <summary>
    /// The title of a rejected document.
    /// </summary>
    public const string RejectedTitle = "Factura electrónica rechazada";

    /// <summary>
    /// The title of a credit note that was not sent.
    /// </summary>
    public const string ReviewTitle = "Nota crédito pendiente de revisión";

    /// <summary>
    /// The text of a rejected document.
    /// </summary>
    /// <param name="tenantName">The copropiedad that bought.</param>
    /// <param name="isCreditNote">Whether it is a credit note and not the invoice.</param>
    /// <param name="byTaxAuthority">Whether the DIAN rejected it; otherwise the provider.</param>
    /// <param name="reasons">Why, as it came.</param>
    /// <returns>The text.</returns>
    public static string Rejected(string tenantName, bool isCreditNote, bool byTaxAuthority, IEnumerable<string> reasons)
    {
        var document = isCreditNote ? "la nota crédito" : "la factura electrónica";
        var who = byTaxAuthority ? "La DIAN" : "El proveedor de facturación";
        var why = string.Join("; ", (reasons ?? []).Where(x => !string.IsNullOrWhiteSpace(x)));

        return string.IsNullOrEmpty(why)
            ? $"{who} rechazó {document} de la orden de {tenantName}. Corrígela y vuelve a enviarla."
            : $"{who} rechazó {document} de la orden de {tenantName}: {why}. Corrígela y vuelve a enviarla.";
    }

    /// <summary>
    /// Why a credit note was not sent: the invoice it corrects is not in the system.
    /// </summary>
    /// <param name="correctedOrderId">The order whose invoice it corrects.</param>
    /// <returns>The reason.</returns>
    public static string WithoutInvoice(Guid correctedOrderId) =>
        $"La orden {correctedOrderId} no tiene factura electrónica en el sistema (se facturó a mano o antes de la facturación electrónica): emite la nota crédito a mano sobre esa factura.";

    /// <summary>
    /// Why a credit note was not sent: the invoice it corrects was rejected.
    /// </summary>
    /// <param name="correctedOrderId">The order whose invoice it corrects.</param>
    /// <returns>The reason.</returns>
    public static string InvoiceRejected(Guid correctedOrderId) =>
        $"La factura de la orden {correctedOrderId} está rechazada: corrígela antes de emitir la nota crédito.";

    /// <summary>
    /// The title of the notice of an invoice that was not sent because the buyer's document is not valid (pendings/744).
    /// </summary>
    public const string InvoiceReviewTitle = "Factura electrónica pendiente de revisión";

    /// <summary>
    /// The language of these texts and of the reasons kept on the order: the one the platform administrator reads.
    /// </summary>
    public const string Language = "es";

    /// <summary>
    /// Why the documents of an order are not sent: the document of the copropiedad cannot go on an invoice as it is.
    /// </summary>
    /// <param name="numberDocument">The document as the order carries it.</param>
    /// <param name="detail">What is wrong with it, as the check digit rule says it.</param>
    /// <returns>The reason.</returns>
    public static string BuyerDocumentIsNotValid(string numberDocument, string detail) =>
        $"El documento de la copropiedad, «{numberDocument}», no sirve para facturar. {detail}";

    /// <summary>
    /// The notice of an invoice that was not sent because the buyer's document is not valid.
    /// </summary>
    /// <param name="tenantName">The copropiedad.</param>
    /// <param name="reason">Why it was not sent.</param>
    /// <returns>The text.</returns>
    public static string InvoiceReview(string tenantName, string reason) =>
        $"La orden de {tenantName} se pagó, pero su factura electrónica no se expidió. {reason} Pide a la copropiedad que corrija su documento en Organización y expide la factura a mano.";

    public static string Review(string tenantName, string reason) => $"La orden de {tenantName} acredita días no prestados, pero la nota crédito no se emitió. {reason}";

    /// <summary>
    /// The template of ms-emails of the email that carries only the invoice, when it arrives after the receipt
    /// (pendings/661, step 4).
    /// </summary>
    public const string InvoiceTemplate = "SubscriptionInvoiceIssued";

    /// <summary>
    /// The variable of the templates of the purchase that says the invoice is attached; empty when it is not.
    /// </summary>
    public const string NoteVariable = "electronic_invoice_note";

    /// <summary>
    /// What the email says when the invoice goes attached.
    /// </summary>
    /// <param name="number">The number of the invoice, its prefix followed by its consecutive.</param>
    /// <returns>The sentence.</returns>
    public static string AttachedNote(string number) =>
        $"También va adjunta la factura electrónica de venta {number}: su XML y un archivo ZIP con el documento validado por la DIAN y su representación gráfica en PDF.";

    /// <summary>
    /// What the email of the purchase says when it goes without the invoice it waited for: the invoice follows apart, when
    /// it is validated with its files or once it is corrected (pendings/661, step 4).
    /// </summary>
    public const string FollowsNote = "La factura electrónica de esta compra te llegará en un correo aparte.";

    /// <summary>
    /// The title of a validated document whose files could not be kept.
    /// </summary>
    public const string FilesStalledTitle = "Factura electrónica sin archivos";

    /// <summary>
    /// The text of a validated document whose files ms-electronicinvoicing gave up keeping: the issuer must keep its XML and
    /// the buyer receives the invoice only with its files, so someone has to retry it (pendings/661, rule 55).
    /// </summary>
    /// <param name="tenantName">The copropiedad that bought.</param>
    /// <param name="isCreditNote">Whether it is a credit note and not the invoice.</param>
    /// <param name="number">Its number, when it has one.</param>
    /// <param name="attempts">How many times the files were asked for.</param>
    /// <returns>The text.</returns>
    public static string FilesStalled(string tenantName, bool isCreditNote, string? number, int attempts)
    {
        var document = isCreditNote ? "la nota crédito" : "la factura electrónica";
        var named = string.IsNullOrWhiteSpace(number) ? document : $"{document} {number}";
        var tries = attempts == 1 ? "1 intento" : $"{attempts.ToString(System.Globalization.CultureInfo.InvariantCulture)} intentos";
        var then = isCreditNote ? "Reintenta el documento para recuperarlos." : "Reintenta el documento para recuperarlos: la factura le llega al comprador en cuanto se guarden.";

        return $"La DIAN validó {named} de la orden de {tenantName}, pero sus archivos no se pudieron guardar después de {tries}. {then}";
    }

    /// <summary>
    /// The name of the XML of the invoice attached to the email.
    /// </summary>
    /// <param name="number">The number of the invoice.</param>
    /// <returns>The name.</returns>
    /// <remarks>
    /// The tax authority's names for the files delivered to the buyer (<c>z</c> and <c>ad</c> followed by the NIT, the code
    /// of the provider, the year and a hexadecimal consecutive of the issuer) need data the providers do not give; the
    /// number of the invoice names them unambiguously.
    /// </remarks>
    public static string XmlFileName(string number) => $"{number}.xml";

    /// <summary>
    /// The name of the ZIP with the attached document and the graphic representation.
    /// </summary>
    /// <param name="number">The number of the invoice.</param>
    /// <returns>The name.</returns>
    public static string ZipFileName(string number) => $"{number}.zip";

    /// <summary>
    /// The name of the attached document inside the ZIP: <c>ad</c>, as the tax authority prefixes it, and the number.
    /// </summary>
    /// <param name="number">The number of the invoice.</param>
    /// <returns>The name.</returns>
    public static string AttachedDocumentEntry(string number) => $"ad{number}.xml";

    /// <summary>
    /// The name of the graphic representation inside the ZIP.
    /// </summary>
    /// <param name="number">The number of the invoice.</param>
    /// <returns>The name.</returns>
    public static string PdfEntry(string number) => $"{number}.pdf";
}
