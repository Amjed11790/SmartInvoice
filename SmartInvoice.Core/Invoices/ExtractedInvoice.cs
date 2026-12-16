namespace SmartInvoice.Core.Invoices;

public record ExtractedInvoice(string InvoiceNumber, DateOnly IssueDate, string SupplierName, string SupplierVatNumber, decimal Subtotal, decimal VatAmount, decimal Total);
