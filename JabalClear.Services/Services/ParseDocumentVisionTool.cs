using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using JabalClear.Data.Enums;
using JabalClear.Services.Services.Interfaces;
using JabalClear.Shared.Dtos;
using JabalClear.Shared.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using TesseractOCR;
using TesseractOCR.Enums;
using TesseractOCR.Pix;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace JabalClear.Services.Services;

public sealed class ParseDocumentVisionTool : IParseDocumentVisionTool
{
    private static readonly Regex StructuredLineRegex = new(
        @"^(?:item\s*[:\-]\s*)?(?<description>[^|;\t]+?)\s*[|;\t]\s*(?:(?:qty|quantity|units)\s*[:=]\s*)?(?<quantity>[\d,.]+)(?:\s*[|;\t]\s*(?:net(?:\s*weight)?|netkg)\s*[:=]\s*(?<net>[\d,.]+))?(?:\s*[|;\t]\s*(?:gross(?:\s*weight)?|grosskg)\s*[:=]\s*(?<gross>[\d,.]+))?(?:\s*[|;\t]\s*(?:value|fob|amount)\s*[:=]\s*(?<value>[\d,.]+))?(?:\s*[|;\t]\s*(?:cartons?|ctns?)\s*[:=]\s*(?<cartons>[\d,.]+))?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex HeaderRegex = new(
        @"(?im)^(?:supplier\s*)?(?:trn|tax\s*registration\s*(?:number|no\.?))\s*[:#\-]?\s*(?<trn>[A-Z0-9\-]{5,})|^(?:commercial\s*)?invoice\s*(?:no\.?|number|#)\s*[:#\-]?\s*(?<invoice>[A-Z0-9\-/]+)|^(?:currency|curr\.?)\s*[:#\-]?\s*(?<currency>[A-Z]{3})|^(?:grand\s*)?(?:total|invoice\s*value|total\s*value)\s*[:#\-]?\s*(?:(?<total_currency>[A-Z]{3})\s*)?(?<total>[\d,.]+)|^(?:incoterms?|terms)\s*[:#\-]?\s*(?<incoterms>[A-Z]{3,})",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private readonly ILogger<ParseDocumentVisionTool> _logger;
    private readonly IAiRuntimeService _aiRuntime;
    private readonly string _tessdataPath;

    public ParseDocumentVisionTool(
        IOptions<AiSettings> settings,
        IAiRuntimeService aiRuntime,
        ILogger<ParseDocumentVisionTool> logger)
    {
        _logger = logger;
        _aiRuntime = aiRuntime;
        _tessdataPath = string.IsNullOrWhiteSpace(settings.Value.TesseractDataPath)
            ? Path.Combine(AppContext.BaseDirectory, "tessdata")
            : settings.Value.TesseractDataPath;
    }

    public async Task<ParsedDocumentDto> ParseAsync(
        ShipmentDocumentUploadDto document,
        CancellationToken cancellationToken = default)
    {
        var text = document.TextContent ?? string.Empty;
        var ocrUsed = false;
        var bytes = await ReadBytesAsync(document, cancellationToken);

        if (string.IsNullOrWhiteSpace(text) && bytes is not null)
        {
            if (IsSpreadsheet(document))
                text = ExtractSpreadsheetText(bytes);
            else if (IsPdf(document))
                text = ExtractPdfText(bytes);
            else if (IsImage(document))
            {
                text = ExtractImageText(bytes);
                ocrUsed = !string.IsNullOrWhiteSpace(text);
                if (!_aiRuntime.IsMockFallback)
                {
                    var visionText = await ExtractVisionTextAsync(document, cancellationToken);
                    if (!string.IsNullOrWhiteSpace(visionText))
                    {
                        text = visionText;
                        ocrUsed = true;
                    }
                }
            }
            else
                text = TryDecodeText(bytes);
        }

        var header = ExtractHeader(text);
        var lines = ParseLines(text);

        return new ParsedDocumentDto(
            document.DocumentType,
            document.FileName ?? document.FileUrl ?? "inline-document",
            text,
            header,
            lines,
            ocrUsed);
    }

    private async Task<string> ExtractVisionTextAsync(ShipmentDocumentUploadDto document, CancellationToken cancellationToken)
    {
        if (_aiRuntime.VisionKernel is null || string.IsNullOrWhiteSpace(document.ContentBase64))
            return string.Empty;

        try
        {
            var contentType = string.IsNullOrWhiteSpace(document.ContentType) ? "image/jpeg" : document.ContentType;
            var history = new ChatHistory();
            history.AddSystemMessage(
                "You are a document vision OCR tool. Return plain extracted text only. " +
                "Preserve supplier TRN, invoice number, currency, total value, incoterms, " +
                "and every invoice or packing-list line with quantities and weights.");
            var userContent = new ChatMessageContentItemCollection
            {
                new TextContent("Extract this trade document exactly; do not infer missing values."),
                new ImageContent($"data:{contentType};base64,{document.ContentBase64}")
            };
            history.AddUserMessage(userContent);
            var chat = _aiRuntime.VisionKernel.GetRequiredService<IChatCompletionService>();
            var response = await chat.GetChatMessageContentAsync(history, cancellationToken: cancellationToken);
            return response.Content ?? string.Empty;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(exception, "Vision model extraction failed; local OCR output will be used.");
            return string.Empty;
        }
    }

    private static async Task<byte[]?> ReadBytesAsync(
        ShipmentDocumentUploadDto document,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(document.ContentBase64))
        {
            try
            {
                return Convert.FromBase64String(document.ContentBase64);
            }
            catch (FormatException)
            {
                return null;
            }
        }

        if (!string.IsNullOrWhiteSpace(document.FileUrl) && File.Exists(document.FileUrl))
            return await File.ReadAllBytesAsync(document.FileUrl, cancellationToken);

        return null;
    }

    private static string ExtractSpreadsheetText(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        var builder = new StringBuilder();

        foreach (var worksheet in workbook.Worksheets)
        {
            foreach (var row in worksheet.RowsUsed())
            {
                var values = row.CellsUsed().Select(x => x.GetFormattedString().Trim()).ToArray();
                if (values.Length > 0)
                    builder.AppendLine(string.Join(" | ", values));
            }
        }

        return builder.ToString();
    }

    private string ExtractPdfText(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        using var pdf = PdfDocument.Open(stream);
        var pages = new List<string>();
        foreach (var page in pdf.GetPages())
        {
            var text = ContentOrderTextExtractor.GetText(page);
            if (!string.IsNullOrWhiteSpace(text))
            {
                pages.Add(text);
                continue;
            }

            foreach (var image in page.GetImages())
            {
                if (image.TryGetPng(out var png))
                {
                    var ocrText = ExtractImageText(png);
                    if (!string.IsNullOrWhiteSpace(ocrText))
                        pages.Add(ocrText);
                }
            }
        }

        return string.Join(Environment.NewLine, pages);
    }

    private string ExtractImageText(byte[] bytes)
    {
        if (!Directory.Exists(_tessdataPath))
        {
            _logger.LogWarning("Tesseract tessdata directory was not found at {Path}.", _tessdataPath);
            return string.Empty;
        }

        try
        {
            using var engine = new Engine(_tessdataPath, Language.English, EngineMode.LstmOnly);
            using var image = Image.LoadFromMemory(bytes);
            using var page = engine.Process(image);
            return page.Text ?? string.Empty;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(exception, "Local OCR could not process the supplied image.");
            return string.Empty;
        }
    }

    private static string TryDecodeText(byte[] bytes)
    {
        try
        {
            return Encoding.UTF8.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return string.Empty;
        }
    }

    private static DocumentHeaderMetadataDto ExtractHeader(string text)
    {
        string? trn = null;
        string? invoice = null;
        string? currency = null;
        decimal? total = null;
        string? incoterms = null;

        foreach (Match match in HeaderRegex.Matches(text))
        {
            if (match.Groups["trn"].Success) trn ??= match.Groups["trn"].Value.Trim();
            if (match.Groups["invoice"].Success) invoice ??= match.Groups["invoice"].Value.Trim();
            if (match.Groups["currency"].Success) currency ??= match.Groups["currency"].Value.Trim().ToUpperInvariant();
            if (match.Groups["total_currency"].Success) currency ??= match.Groups["total_currency"].Value.Trim().ToUpperInvariant();
            if (match.Groups["total"].Success && TryParseDecimal(match.Groups["total"].Value, out var parsedTotal)) total ??= parsedTotal;
            if (match.Groups["incoterms"].Success) incoterms ??= match.Groups["incoterms"].Value.Trim().ToUpperInvariant();
        }

        return new DocumentHeaderMetadataDto(trn, invoice, currency, total, incoterms);
    }

    private static IReadOnlyList<ParsedDocumentLineDto> ParseLines(string text)
    {
        var result = new List<ParsedDocumentLineDto>();

        foreach (var rawLine in text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrWhiteSpace(line) || IsHeaderLine(line))
                continue;

            var match = StructuredLineRegex.Match(line);
            if (match.Success && TryParseDecimal(match.Groups["quantity"].Value, out var quantity))
            {
                result.Add(new ParsedDocumentLineDto(
                    CleanDescription(match.Groups["description"].Value),
                    quantity,
                    TryParseOptionalDecimal(match.Groups["net"].Value),
                    TryParseOptionalDecimal(match.Groups["gross"].Value),
                    TryParseOptionalDecimal(match.Groups["value"].Value),
                    TryParseOptionalDecimal(match.Groups["cartons"].Value)));
                continue;
            }

            var columns = line.Split([',', ';', '\t', '|'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (columns.Length >= 2 && TryParseDecimal(columns[1], out quantity))
            {
                result.Add(new ParsedDocumentLineDto(
                    CleanDescription(columns[0]),
                    quantity,
                    columns.Length > 2 ? TryParseOptionalDecimal(columns[2]) : null,
                    columns.Length > 3 ? TryParseOptionalDecimal(columns[3]) : null,
                    columns.Length > 4 ? TryParseOptionalDecimal(columns[4]) : null,
                    columns.Length > 5 ? TryParseOptionalDecimal(columns[5]) : null));
            }
        }

        return result.Where(x => !string.IsNullOrWhiteSpace(x.Description)).ToArray();
    }

    private static bool IsHeaderLine(string line)
        => line.StartsWith("description", StringComparison.OrdinalIgnoreCase) ||
           line.StartsWith("item", StringComparison.OrdinalIgnoreCase) && !line.Contains('|');

    private static bool IsSpreadsheet(ShipmentDocumentUploadDto document)
        => document.ContentType?.Contains("spreadsheet", StringComparison.OrdinalIgnoreCase) == true ||
           document.FileName?.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase) == true ||
           document.FileName?.EndsWith(".xlsm", StringComparison.OrdinalIgnoreCase) == true;

    private static bool IsPdf(ShipmentDocumentUploadDto document)
        => document.ContentType?.Equals("application/pdf", StringComparison.OrdinalIgnoreCase) == true ||
           document.FileName?.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) == true;

    private static bool IsImage(ShipmentDocumentUploadDto document)
        => document.ContentType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) == true ||
           new[] { ".png", ".jpg", ".jpeg", ".bmp", ".tif", ".tiff", ".webp" }
               .Any(x => document.FileName?.EndsWith(x, StringComparison.OrdinalIgnoreCase) == true);

    private static string CleanDescription(string value)
        => value.Trim().Trim(':', '-', '"');

    private static bool TryParseDecimal(string value, out decimal result)
        => decimal.TryParse(value.Replace(",", string.Empty), NumberStyles.Number, CultureInfo.InvariantCulture, out result);

    private static decimal? TryParseOptionalDecimal(string value)
        => TryParseDecimal(value, out var result) ? result : null;
}
