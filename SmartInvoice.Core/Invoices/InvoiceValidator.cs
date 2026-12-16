namespace SmartInvoice.Core.Invoices;

public static class InvoiceValidator
{
    private const decimal VatRate = 0.15m;
    private const decimal Tolerance = 0.01m;

    public static IReadOnlyList<string> Validate(ExtractedInvoice inv)
    {
        var errors = new List<string>();

        // 1. الرقم الضريبي السعودي: 15 رقم، يبدأ وينتهي بـ 3
        if (inv.SupplierVatNumber is not { Length: 15 } vat || !vat.All(char.IsDigit)
            || vat[0] != '3' || vat[^1] != '3')
            errors.Add("الرقم الضريبي غير صالح");

        // 2. الضريبة = 15% من المبلغ
        var expectedVat = Math.Round(inv.Subtotal * VatRate, 2);
        if (Math.Abs(expectedVat - inv.VatAmount) > Tolerance)
            errors.Add($"الضريبة غلط: المتوقع {expectedVat:F2} والمستخرج {inv.VatAmount:F2}");

        // 3. المجموع = المبلغ + الضريبة
        if (Math.Abs(inv.Subtotal + inv.VatAmount - inv.Total) > Tolerance)
            errors.Add("المجموع لا يساوي المبلغ + الضريبة");

        // 4. التاريخ منطقي
        if (inv.IssueDate > DateOnly.FromDateTime(DateTime.Today))
            errors.Add("تاريخ الفاتورة في المستقبل");

        return errors;
    }
}