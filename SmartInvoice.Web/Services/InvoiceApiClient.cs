using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using SmartInvoice.Web.Models;

namespace SmartInvoice.Web.Services;

public class InvoiceApiClient(HttpClient http)
{
    // camelCase + الـ enum كنص ("NeedsReview")، زي ما الـ Api بيبعت
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<List<InvoiceDto>> ListAsync(CancellationToken ct) =>
        await http.GetFromJsonAsync<List<InvoiceDto>>("invoices", Json, ct) ?? [];

    public async Task<InvoiceDetailsDto?> GetAsync(Guid id, CancellationToken ct)
    {
        using var res = await http.GetAsync($"invoices/{id}", ct);
        if (res.StatusCode == HttpStatusCode.NotFound) return null;
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<InvoiceDetailsDto>(Json, ct);
    }

    public async Task<(Stream Content, string ContentType)?> GetFileAsync(Guid id, CancellationToken ct)
    {
        var res = await http.GetAsync($"invoices/{id}/file", HttpCompletionOption.ResponseHeadersRead, ct);
        if (!res.IsSuccessStatusCode) { res.Dispose(); return null; }

        var type = res.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
        return (await res.Content.ReadAsStreamAsync(ct), type);
    }

    public async Task<ApiResult<InvoiceDto>> UploadAsync(IFormFile file, CancellationToken ct)
    {
        using var content = new MultipartFormDataContent();
        var part = new StreamContent(file.OpenReadStream());
        part.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
        content.Add(part, "file", file.FileName);

        using var res = await http.PostAsync("invoices/extract-file", content, ct);
        return await ReadAsync<InvoiceDto>(res, ct);
    }

    public Task<ApiResult<InvoiceDto>> ApproveAsync(Guid id, string reviewer, CancellationToken ct) =>
        PostReviewAsync($"invoices/{id}/approve", new { reviewer }, ct);

    public Task<ApiResult<InvoiceDto>> RejectAsync(Guid id, string reviewer, string reason, CancellationToken ct) =>
        PostReviewAsync($"invoices/{id}/reject", new { reviewer, reason }, ct);

    private async Task<ApiResult<InvoiceDto>> PostReviewAsync(string url, object body, CancellationToken ct)
    {
        using var res = await http.PostAsJsonAsync(url, body, Json, ct);
        return await ReadAsync<InvoiceDto>(res, ct);
    }

    // نجاح ← القيمة. فشل ← رسالة الخطأ اللي الـ Api بعتها (أو رسالة عامة)
    private static async Task<ApiResult<T>> ReadAsync<T>(HttpResponseMessage res, CancellationToken ct)
    {
        if (res.IsSuccessStatusCode)
            return new(await res.Content.ReadFromJsonAsync<T>(Json, ct), null);

        if (res.StatusCode == HttpStatusCode.NotFound)
            return new(default, "الفاتورة غير موجودة");

        try
        {
            var err = await res.Content.ReadFromJsonAsync<ErrorDto>(Json, ct);
            return new(default, err?.Error ?? $"خطأ من الخادم ({(int)res.StatusCode})");
        }
        catch (JsonException)
        {
            return new(default, $"خطأ من الخادم ({(int)res.StatusCode})");
        }
    }
}