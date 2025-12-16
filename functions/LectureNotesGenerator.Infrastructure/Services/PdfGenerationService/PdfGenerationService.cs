using LectureNotesGenerator.Core.Interfaces.PdfGenerationService;
using LectureNotesGenerator.Core.Interfaces.StorageService;
using Microsoft.Extensions.Logging;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace LectureNotesGenerator.Infrastructure.Services.PdfGenerationService;

/// <summary>
/// Реализация сервиса для генерации PDF-файла и его загрузки в Object Storage.
/// </summary>
public class PdfGenerationService(IStorageService storageService, ILogger<PdfGenerationService> logger) : IPdfGenerationService
{
    /// <inheritdoc />
    public async Task<string> GeneratePdfAsync(string summary, string title, CancellationToken cancellationToken)
    {
        logger.LogDebug("Starting PDF generation for title '{Title}'", title);
        var tempPdfPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.pdf");

        using (var document = new PdfDocument())
        {
            document.Info.Title = title;

            var page = document.AddPage();
            var gfx = XGraphics.FromPdfPage(page);

            var titleFont = new XFont("Arial", 18, XFontStyleEx.Bold);
            var textFont = new XFont("Arial", 12, XFontStyleEx.Regular);

            gfx.DrawString(title, titleFont, XBrushes.Black, new XRect(
                    XUnit.FromPoint(40).Point,
                    XUnit.FromPoint(40).Point,
                    page.Width.Point - XUnit.FromPoint(80).Point,
                    XUnit.FromPoint(40).Point),
                XStringFormats.TopLeft);

            gfx.DrawString(summary, textFont, XBrushes.Black, new XRect(
                    XUnit.FromPoint(40).Point,
                    XUnit.FromPoint(80).Point,
                    page.Width.Point - XUnit.FromPoint(80).Point,
                    page.Height.Point - XUnit.FromPoint(120).Point),
                XStringFormats.TopLeft);

            await document.SaveAsync(tempPdfPath);
        }

        logger.LogDebug("PDF saved to temporary path {TempPdfPath}", tempPdfPath);

        var objectKey = storageService.GenerateObjectKey(Guid.NewGuid(), "pdf");
        await storageService.UploadFileAsync(tempPdfPath, objectKey, cancellationToken);

        var fileUrl = await storageService.GetFileUrlAsync(objectKey);
        logger.LogDebug("PDF uploaded and available at {FileUrl}", fileUrl);

        return fileUrl;
    }
}