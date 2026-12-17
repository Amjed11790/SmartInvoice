namespace SmartInvoice.Core.Invoices;

public static class InvoiceValidator
{
    public static IReadOnlyList<string> Validate(ExtractedInvoice inv, decimal? vatRate, TaxOptions tax)
    {
        var errors = new List<string>();

        // 1. الرقم الضريبي: القاعدة دي خاصة بالسعودية
        if (tax.CountryCode == "SA" &&
            (inv.SupplierVatNumber is not { Length: 15 } vat || !vat.All(char.IsDigit)
             || vat[0] != '3' || vat[^1] != '3'))
            errors.Add("الرقم الضريبي غير صالح");

        // 2. الضريبة = النسبة السارية في تاريخ الفاتورة
        if (vatRate is null)
            errors.Add($"لا توجد نسبة ضريبة سارية لـ {tax.CountryCode} في {inv.IssueDate:yyyy-MM-dd}");
        else
        {
            var expectedVat = Math.Round(inv.Subtotal * vatRate.Value, 2);
            if (Math.Abs(expectedVat - inv.VatAmount) > tax.Tolerance)
                errors.Add($"الضريبة غلط ({vatRate:P0}): المتوقع {expectedVat:F2} والمستخرج {inv.VatAmount:F2}");
        }

        // 3. المجموع = المبلغ + الضريبة
        if (Math.Abs(inv.Subtotal + inv.VatAmount - inv.Total) > tax.Tolerance)
            errors.Add("المجموع لا يساوي المبلغ + الضريبة");

        // 4. التاريخ منطقي
        if (inv.IssueDate > DateOnly.FromDateTime(DateTime.Today))
            errors.Add("تاريخ الفاتورة في المستقبل");

        return errors;
    }
}