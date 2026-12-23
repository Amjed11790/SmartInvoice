using Microsoft.AspNetCore.Mvc;
using SmartInvoice.Web.Services;

namespace SmartInvoice.Web.Controllers;

public class InvoicesController(InvoiceApiClient api) : Controller
{
    // مؤقت: في الخطوة 7 هييجي من المستخدم اللي عامل login
    private const string Reviewer = "web-user";

    // GET /Invoices
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await api.ListAsync(ct));

    // GET /Invoices/Upload
    [HttpGet]
    public IActionResult Upload() => View();

    // POST /Invoices/Upload
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0 || string.IsNullOrEmpty(file.ContentType))
        {
            ModelState.AddModelError("", "اختار ملف الأول");
            return View();
        }

        try
        {
            var result = await api.UploadAsync(file, ct);
            if (result.Value is null)
            {
                ModelState.AddModelError("", result.Error ?? "حصل خطأ غير متوقع");
                return View();
            }

            TempData["Message"] = result.Value.Duplicate
                ? "الملف ده مرفوع قبل كده، ودي الفاتورة الأصلية"
                : "تم رفع الفاتورة وقراءتها";
            return RedirectToAction(nameof(Review), new { id = result.Value.Id });
        }
        catch (Exception ex) when (ex is HttpRequestException
            || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            ModelState.AddModelError("", "الخدمة مش متاحة دلوقتي، جرّب بعد شوية");
            return View();
        }
    }

    // GET /Invoices/Review/{id}
    [HttpGet]
    public async Task<IActionResult> Review(Guid id, CancellationToken ct)
    {
        var details = await api.GetAsync(id, ct);
        return details is null ? NotFound() : View(details);
    }

    // GET /Invoices/Document/{id}
    [HttpGet]
    public async Task<IActionResult> Document(Guid id, CancellationToken ct)
    {
        if (await api.GetFileAsync(id, ct) is not { } doc) return NotFound();

        Response.Headers.XContentTypeOptions = "nosniff";
        return File(doc.Content, doc.ContentType);
    }

    // POST /Invoices/Approve/{id}
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        var result = await api.ApproveAsync(id, Reviewer, ct);
        return BackToReview(id, result.Error, "تم اعتماد الفاتورة");
    }

    // POST /Invoices/Reject/{id}
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(Guid id, string? reason, CancellationToken ct)
    {
        var result = await api.RejectAsync(id, Reviewer, reason ?? "", ct);
        return BackToReview(id, result.Error, "تم رفض الفاتورة");
    }

    private IActionResult BackToReview(Guid id, string? error, string success)
    {
        if (error is null) TempData["Message"] = success;
        else TempData["Error"] = error;

        return RedirectToAction(nameof(Review), new { id });
    }
}