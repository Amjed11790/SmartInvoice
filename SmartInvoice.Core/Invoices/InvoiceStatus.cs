namespace SmartInvoice.Core.Invoices;

public enum InvoiceStatus
{
    NeedsReview = 0,       // فيها أخطاء أو الاستخراج فشل
    ReadyForApproval = 1,  // سليمة، مستنية اعتماد بشري
    Approved = 2,
    Rejected = 3
}