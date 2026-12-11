using CodeDesignPlus.Net.Exceptions;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects;
using CodeDesignPlus.Net.Mongo.Extensions;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;

namespace CodeDesignPlus.Net.Microservice.Licenses.Domain.Test;

/// <summary>
/// What the order keeps for its electronic invoice (pendings/661).
/// </summary>
public class OrderElectronicInvoiceTest
{
    private static readonly Instant Now = Instant.FromUtc(2026, 11, 10, 15, 0);

    public OrderElectronicInvoiceTest()
    {
        MongoSerializerRegistration.RegisterSerializers();
    }

    private static OrderElectronicDocument Invoice(Guid orderId) => OrderElectronicDocument.Requested(Guid.NewGuid(), $"license-order:{orderId}", null, Now);

    /// <summary>
    /// The approval keeps with what the payer paid: the invoice translates it to the tax authority's payment means.
    /// </summary>
    [Fact]
    public void SetPaymentStatus_ApprovedWithACard_KeepsTheInstrumentAndTheCardType()
    {
        // Arrange
        var order = OrdenDePrueba.Nueva();

        // Act
        order.SetPaymentStatus(PaymentStatus.Succeeded, OrdenDePrueba.BuyerId, paymentMethodType: " CARD ", cardType: "DEBIT");

        // Assert
        Assert.Equal(("CARD", "DEBIT"), (order.PaymentMethodType, order.CardType));
    }

    [Fact]
    public void SetPaymentStatus_Declined_KeepsNoInstrument()
    {
        // Arrange
        var order = OrdenDePrueba.Nueva();

        // Act
        order.SetPaymentStatus(PaymentStatus.Failed, OrdenDePrueba.BuyerId, paymentMethodType: "CARD", cardType: "CREDIT");

        // Assert
        Assert.Equal(((string?)null, (string?)null), (order.PaymentMethodType, order.CardType));
    }

    [Fact]
    public void SetPaymentStatus_Approved_KnowsWhenItWasPaid()
    {
        // Arrange
        var order = OrdenDePrueba.Nueva();

        // Act
        order.SetPaymentStatus(PaymentStatus.Succeeded, OrdenDePrueba.BuyerId);

        // Assert
        Assert.NotNull(order.PaidAt);
    }

    [Fact]
    public void RequestElectronicDocuments_UnpaidOrder_IsRefused()
    {
        // Arrange
        var order = OrdenDePrueba.Nueva();

        // Act
        var exception = Assert.Throws<CodeDesignPlusException>(() => order.RequestElectronicDocuments(Invoice(order.Id), []));

        // Assert
        Assert.Equal(Errors.OnlyAPaidOrderIsInvoiced.Code, exception.Code);
    }

    [Fact]
    public void ElectronicDocumentOf_IdOfACreditNote_FindsTheNote()
    {
        // Arrange
        var order = OrdenDePrueba.Nueva();
        var note = OrderElectronicDocument.Requested(Guid.NewGuid(), "license-order:x:credit-note:y", Guid.NewGuid(), Now);

        order.SetPaymentStatus(PaymentStatus.Succeeded, OrdenDePrueba.BuyerId);
        order.RequestElectronicDocuments(Invoice(order.Id), [note]);

        // Act
        var found = order.ElectronicDocumentOf(note.DocumentId);

        // Assert
        Assert.Same(note, found);
    }

    /// <summary>
    /// A rejection keeps the number the document already had and says why.
    /// </summary>
    [Fact]
    public void Reject_RequestedDocument_KeepsWhy()
    {
        // Arrange
        var invoice = Invoice(Guid.NewGuid());

        // Act
        var rejected = invoice.Reject("SETP", 7, ["FAK24"], Now);

        // Assert
        Assert.Equal((ElectronicDocumentState.Rejected, "SETP7", "FAK24"), (rejected.State, rejected.Number, Assert.Single(rejected.Reasons)));
    }

    /// <summary>
    /// The orders stored before pendings/661 do not carry the members it added: they read as absent (rule 31).
    /// </summary>
    [Fact]
    public void Deserialize_OrderStoredBeforeTheInvoice_ReadsTheNewMembersAsAbsent()
    {
        // Arrange
        var order = OrdenDePrueba.Nueva();

        order.SetPaymentStatus(PaymentStatus.Succeeded, OrdenDePrueba.BuyerId, paymentMethodType: "CARD", cardType: "CREDIT");
        order.RequestElectronicDocuments(Invoice(order.Id), [OrderElectronicDocument.ForReview(Guid.NewGuid(), "r", Guid.NewGuid(), "sin factura", Now)]);

        var document = order.ToBsonDocument();

        foreach (var member in new[] { "PaymentMethodType", "CardType", "Invoice", "CreditNotes" })
        {
            document.Remove(member);
        }

        // Act
        var read = BsonSerializer.Deserialize<OrderAggregate>(document);

        // Assert
        Assert.Equal(((string?)null, (string?)null, false, false), (read.PaymentMethodType, read.CardType, read.Invoice is not null, read.CreditNotes is not null));
    }

    /// <summary>
    /// An order with its invoice and notes stored reads them back as they were.
    /// </summary>
    [Fact]
    public void Deserialize_OrderWithItsInvoice_ReadsItBack()
    {
        // Arrange
        var order = OrdenDePrueba.Nueva();
        var invoice = Invoice(order.Id).Validate("SETP", 990000001, "cufe-1", new LocalDate(2026, 11, 10), Now, null, new FileAttachment(Guid.NewGuid(), "SETP990000001.pdf", "electronic-invoicing"));

        order.SetPaymentStatus(PaymentStatus.Succeeded, OrdenDePrueba.BuyerId);
        order.RequestElectronicDocuments(invoice, []);

        // Act
        var read = BsonSerializer.Deserialize<OrderAggregate>(order.ToBsonDocument());

        // Assert
        Assert.Equal((ElectronicDocumentState.Validated, "cufe-1", (LocalDate?)new LocalDate(2026, 11, 10), "SETP990000001.pdf"), (read.Invoice!.State, read.Invoice.Cufe, read.Invoice.IssueDate, read.Invoice.Pdf!.Name));
    }

    /// <summary>
    /// The buyer receives the invoice only once it is validated with its XML, its attached document and its PDF.
    /// </summary>
    [Fact]
    public void CanBeDelivered_ValidatedWithoutTheAttachedDocument_IsFalse()
    {
        // Arrange
        var file = new FileAttachment(Guid.NewGuid(), "SETP990000001.xml", "platform-electronic-documents");

        // Act
        var invoice = Invoice(Guid.NewGuid()).Validate("SETP", 990000001, "cufe-1", null, Now, file, file);

        // Assert
        Assert.Equal((false, true), (invoice.CanBeDelivered, (invoice with { AttachedDocument = file }).CanBeDelivered));
    }

    /// <summary>
    /// The files that arrive after the validation are kept on the validated document; a document not validated refuses them.
    /// </summary>
    [Fact]
    public void KeepFiles_DocumentNotValidated_IsRefused()
    {
        // Arrange
        var file = new FileAttachment(Guid.NewGuid(), "SETP990000001.xml", "platform-electronic-documents");

        // Act
        var exception = Assert.Throws<CodeDesignPlusException>(() => Invoice(Guid.NewGuid()).KeepFiles(file, file, file, Now));

        // Assert
        Assert.Equal(Errors.OnlyAValidatedDocumentKeepsFiles.GetCode(), exception.Code);
    }

    [Fact]
    public void KeepFiles_ValidatedDocument_KeepsTheXmlTheAttachedDocumentAndThePdf()
    {
        // Arrange
        var xml = new FileAttachment(Guid.NewGuid(), "SETP990000001.xml", "platform-electronic-documents");
        var attached = new FileAttachment(Guid.NewGuid(), "SETP990000001-attached.xml", "platform-electronic-documents");
        var pdf = new FileAttachment(Guid.NewGuid(), "SETP990000001.pdf", "platform-electronic-documents");

        // Act
        var kept = Invoice(Guid.NewGuid()).Validate("SETP", 990000001, "cufe-1", null, Now, null, null).KeepFiles(xml, attached, pdf, Now);

        // Assert
        Assert.True(kept.CanBeDelivered);
    }

    /// <summary>
    /// The attached document and the marks of the email are stored and read back; an order stored before them reads them as
    /// absent, so it never waits nor sends its email again (rule 31).
    /// </summary>
    [Fact]
    public void Deserialize_OrderWithItsAttachedDocumentAndItsEmailMarks_ReadsThemBack()
    {
        // Arrange
        var order = OrdenDePrueba.Nueva();
        var attached = new FileAttachment(Guid.NewGuid(), "SETP990000001-attached.xml", "platform-electronic-documents");

        order.SetPaymentStatus(PaymentStatus.Succeeded, OrdenDePrueba.BuyerId);
        order.RequestElectronicDocuments(Invoice(order.Id).Validate("SETP", 990000001, "cufe-1", null, Now, null, null, attached), []);
        order.WaitForInvoiceBeforeEmail(Now + Duration.FromMinutes(30));
        order.MarkReceiptEmailSent(Now, withInvoice: true);

        var document = order.ToBsonDocument();
        var old = order.ToBsonDocument();

        foreach (var member in new[] { "ReceiptEmailWaitsUntil", "ReceiptEmailSentAt", "InvoiceEmailSentAt" })
        {
            old.Remove(member);
        }

        // Act
        var read = BsonSerializer.Deserialize<OrderAggregate>(document);
        var before = BsonSerializer.Deserialize<OrderAggregate>(old);

        // Assert
        Assert.Equal(
            (attached.Id, (Instant?)(Now + Duration.FromMinutes(30)), (Instant?)Now, (Instant?)Now, (Instant?)null, (Instant?)null),
            (read.Invoice!.AttachedDocument!.Id, read.ReceiptEmailWaitsUntil, read.ReceiptEmailSentAt, read.InvoiceEmailSentAt, before.ReceiptEmailWaitsUntil, before.ReceiptEmailSentAt));
    }

    /// <summary>
    /// The stall of the files is kept on the validated document and stored; a document stored before it reads it as absent
    /// (rule 31).
    /// </summary>
    [Fact]
    public void Deserialize_InvoiceWithItsFilesStalled_ReadsItBack()
    {
        // Arrange
        var order = OrdenDePrueba.Nueva();

        order.SetPaymentStatus(PaymentStatus.Succeeded, OrdenDePrueba.BuyerId);
        order.RequestElectronicDocuments(Invoice(order.Id).Validate("SETP", 990000001, "cufe-1", null, Now, null, null).StallFiles(Now + Duration.FromHours(1)), []);

        var document = order.ToBsonDocument();
        var old = order.ToBsonDocument();

        old["Invoice"].AsBsonDocument.Remove("FilesStalledAt");

        // Act
        var read = BsonSerializer.Deserialize<OrderAggregate>(document);
        var before = BsonSerializer.Deserialize<OrderAggregate>(old);

        // Assert
        Assert.Equal(((Instant?)(Now + Duration.FromHours(1)), true, (Instant?)null, false), (read.Invoice!.FilesStalledAt, read.Invoice.IsHeld, before.Invoice!.FilesStalledAt, before.Invoice.IsHeld));
    }

    [Fact]
    public void StallFiles_DocumentNotValidated_IsRefused()
    {
        // Act
        var exception = Assert.Throws<CodeDesignPlusException>(() => Invoice(Guid.NewGuid()).StallFiles(Now));

        // Assert
        Assert.Equal(Errors.OnlyAValidatedDocumentKeepsFiles.GetCode(), exception.Code);
    }

    /// <summary>
    /// A stall that arrives after the three files were kept is older than the files: the document does not change.
    /// </summary>
    [Fact]
    public void StallFiles_ThreeFilesAlreadyKept_ChangesNothing()
    {
        // Arrange
        var validated = Invoice(Guid.NewGuid()).Validate("SETP", 990000001, "cufe-1", null, Now, Xml(), Pdf(), Attached());

        // Act
        var stalled = validated.StallFiles(Now + Duration.FromHours(1));

        // Assert
        Assert.Equal((validated, (Instant?)null, false), (stalled, stalled.FilesStalledAt, stalled.IsHeld));
    }

    /// <summary>
    /// The files kept after a retry end the stall: the invoice can be delivered again.
    /// </summary>
    [Fact]
    public void KeepFiles_AfterTheStall_EndsIt()
    {
        // Arrange
        var file = new FileAttachment(Guid.NewGuid(), "SETP990000001.xml", "platform-electronic-documents");
        var stalled = Invoice(Guid.NewGuid()).Validate("SETP", 990000001, "cufe-1", null, Now, null, null).StallFiles(Now);

        // Act
        var kept = stalled.KeepFiles(file, file, file, Now + Duration.FromHours(2));

        // Assert
        Assert.Equal((true, (Instant?)null, false, true), (stalled.IsHeld, kept.FilesStalledAt, kept.IsHeld, kept.CanBeDelivered));
    }

    [Fact]
    public void StallFiles_XmlKeptWithoutThePdf_HoldsIt()
    {
        // Arrange
        var validated = Invoice(Guid.NewGuid()).Validate("SETP", 990000001, "cufe-1", null, Now, Xml(), null, Attached());

        // Act
        var stalled = validated.StallFiles(Now + Duration.FromHours(1));

        // Assert
        Assert.Equal(((Instant?)(Now + Duration.FromHours(1)), true), (stalled.FilesStalledAt, stalled.IsHeld));
    }

    [Fact]
    public void StallFiles_XmlKeptWithoutTheAttachedDocument_HoldsIt()
    {
        // Arrange
        var validated = Invoice(Guid.NewGuid()).Validate("SETP", 990000001, "cufe-1", null, Now, Xml(), Pdf());

        // Act
        var stalled = validated.StallFiles(Now + Duration.FromHours(1));

        // Assert
        Assert.Equal(((Instant?)(Now + Duration.FromHours(1)), true), (stalled.FilesStalledAt, stalled.IsHeld));
    }

    [Fact]
    public void StallFiles_WithoutTheXml_HoldsIt()
    {
        // Arrange
        var validated = Invoice(Guid.NewGuid()).Validate("SETP", 990000001, "cufe-1", null, Now, null, Pdf(), Attached());

        // Act
        var stalled = validated.StallFiles(Now + Duration.FromHours(1));

        // Assert
        Assert.Equal(((Instant?)(Now + Duration.FromHours(1)), true), (stalled.FilesStalledAt, stalled.IsHeld));
    }

    private static FileAttachment Xml() => new(Guid.NewGuid(), "SETP990000001.xml", "platform-electronic-documents");

    private static FileAttachment Pdf() => new(Guid.NewGuid(), "SETP990000001.pdf", "platform-electronic-documents");

    private static FileAttachment Attached() => new(Guid.NewGuid(), "SETP990000001-attached.xml", "platform-electronic-documents");

    [Theory]
    [InlineData(ElectronicDocumentState.Rejected, true)]
    [InlineData(ElectronicDocumentState.NeedsReview, true)]
    [InlineData(ElectronicDocumentState.Requested, false)]
    public void IsHeld_ByState_OnlyWhatWaitsForAPerson(ElectronicDocumentState state, bool held)
    {
        // Act
        var document = Invoice(Guid.NewGuid()) with { State = state };

        // Assert
        Assert.Equal(held, document.IsHeld);
    }
}
