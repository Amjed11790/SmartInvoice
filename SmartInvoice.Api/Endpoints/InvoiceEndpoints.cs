using Microsoft.AspNetCore.Http.HttpResults;
using SmartInvoice.Agents;
using SmartInvoice.Core.Invoices;

namespace SmartInvoice.Api.Endpoints;

public static class InvoiceEndpoints
{
    public static IEndpointRouteBuilder MapInvoiceEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/invoices").WithTags("Invoices");

        g.MapPost("/extract", ExtractText);
        g.MapPost("/extract-file", ExtractFile).DisableAntiforgery();
        g.MapGet("/", List);
        g.MapGet("/{id:guid}", GetById);
        g.MapGet("/{id:guid}/file", GetFile);
        g.MapPost("/{id:guid}/approve", Approve);
        g.MapPost("/{id:guid}/reject", Reject);

        return app;
    }

    // POST /invoices/extract: تجربة من نص، ما بيتحفظش
    static async Task<Ok<ExtractionResult>> ExtractText(
        InvoiceText body, InvoiceExtractor extractor, CancellationToken ct) =>
        TypedResults.Ok(await extractor.ExtractAsync(body.Text, ct));

    // POST /invoices/extract-file: فحص ثم استخراج ثم حفظ
    static async Task<Results<Ok<InvoiceDto>, BadRequest<ErrorDto>>> ExtractFile(
        IFormFile file, InvoiceIntakeService intake, CancellationToken ct)
    {
        var error = InvoiceFileRules.Validate(file.Length, file.ContentType);
        if (error is not null) return TypedResults.BadRequest(new ErrorDto(error));

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var data = ms.ToArray();

        error = InvoiceFileRules.ValidateContent(data, file.ContentType);
        if (error is not null) return TypedResults.BadRequest(new ErrorDto(error));

        var result = await intake.ProcessAsync(file.FileName, file.ContentType, data, ct);
        return TypedResults.Ok(InvoiceDto.From(result.Invoice, result.IsDuplicate));
    }

    // GET /invoices
    static async Task<Ok<List<InvoiceDto>>> List(IInvoiceStore store, CancellationToken ct) =>
        TypedResults.Ok((await store.ListAsync(ct)).Select(i => InvoiceDto.From(i)).ToList());

    // GET /invoices/{id}: الفاتورة + التكرارات المحتملة
    static async Task<Results<Ok<InvoiceDetailsDto>, NotFound>> GetById(
        Guid id, IInvoiceStore store, CancellationToken ct)
    {
        var i = await store.GetAsync(id, ct);
        if (i is null) return TypedResults.NotFound();

        var dups = await store.FindPossibleDuplicatesAsync(i.SupplierVatNumber, i.InvoiceNumber, i.Id, ct);
        return TypedResults.Ok(new InvoiceDetailsDto(
            InvoiceDto.From(i),
            dups.Select(d => new DuplicateDto(d.Id, d.InvoiceNumber, d.Status, d.CreatedAt)).ToList()));
    }

    // GET /invoices/{id}/file
    static async Task<Results<FileStreamHttpResult, NotFound>> GetFile(
        Guid id, IInvoiceStore store, IFileStorage files, CancellationToken ct)
    {
        var i = await store.GetAsync(id, ct);
        if (i is null) return TypedResults.NotFound();

        return TypedResults.File(files.OpenRead(i.StoredPath), i.ContentType);
    }

    // POST /invoices/{id}/approve
    static Task<Results<Ok<InvoiceDto>, NotFound, Conflict<ErrorDto>, BadRequest<ErrorDto>>> Approve(
        Guid id, ReviewRequest body, IInvoiceStore store, CancellationToken ct) =>
        Review(id, store, ct, i => i.Approve(body.Reviewer));

    // POST /invoices/{id}/reject
    static Task<Results<Ok<InvoiceDto>, NotFound, Conflict<ErrorDto>, BadRequest<ErrorDto>>> Reject(
        Guid id, ReviewRequest body, IInvoiceStore store, CancellationToken ct) =>
        Review(id, store, ct, i => i.Reject(body.Reviewer, body.Reason ?? ""));

    // القواعد في Invoice نفسها، وهنا بس بنترجم الاستثناء لـ HTTP
    static async Task<Results<Ok<InvoiceDto>, NotFound, Conflict<ErrorDto>, BadRequest<ErrorDto>>> Review(
        Guid id, IInvoiceStore store, CancellationToken ct, Action<Invoice> action)
    {
        var i = await store.GetAsync(id, ct);
        if (i is null) return TypedResults.NotFound();

        try { action(i); }
        catch (InvalidOperationException ex) { return TypedResults.Conflict(new ErrorDto(ex.Message)); }
        catch (ArgumentException ex) { return TypedResults.BadRequest(new ErrorDto(ex.Message)); }

        await store.SaveChangesAsync(ct);
        return TypedResults.Ok(InvoiceDto.From(i));
    }
}