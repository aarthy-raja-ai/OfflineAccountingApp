using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Models;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage;
using Windows.Storage.Streams;

namespace OfflineAccounting.WPF.Services;

/// <summary>
/// OCR service implementation using Windows.Media.Ocr
/// </summary>
public class OcrService : IOcrService
{
    private OcrEngine? _ocrEngine;

    public async Task<bool> IsOcrAvailableAsync()
    {
        try
        {
            // Try to get OCR engine for English or system language
            _ocrEngine = OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("en-US"))
                         ?? OcrEngine.TryCreateFromUserProfileLanguages();

            return _ocrEngine != null;
        }
        catch
        {
            return false;
        }
    }

    public async Task<(string Text, double Confidence)> ExtractTextAsync(string imagePath)
    {
        if (!File.Exists(imagePath))
            throw new FileNotFoundException("Image file not found", imagePath);

        // Ensure OCR engine is initialized
        if (_ocrEngine == null)
        {
            var isAvailable = await IsOcrAvailableAsync();
            if (!isAvailable)
                throw new InvalidOperationException("OCR is not available on this system");
        }

        // Load the image file
        var storageFile = await StorageFile.GetFileFromPathAsync(imagePath);
        using var stream = await storageFile.OpenAsync(FileAccessMode.Read);
        
        // Decode the image
        var decoder = await BitmapDecoder.CreateAsync(stream);
        var softwareBitmap = await decoder.GetSoftwareBitmapAsync();

        // Perform OCR
        var result = await _ocrEngine!.RecognizeAsync(softwareBitmap);

        // Calculate average confidence
        double totalConfidence = 0;
        int wordCount = 0;

        foreach (var line in result.Lines)
        {
            foreach (var word in line.Words)
            {
                // Windows OCR doesn't provide individual word confidence
                // so we estimate based on overall result
                wordCount++;
            }
        }

        // Windows.Media.Ocr doesn't provide confidence scores directly
        // We estimate based on whether we got results
        double confidence = result.Lines.Count > 0 ? 0.8 : 0.0;

        return (result.Text, confidence);
    }

    public async Task<PurchaseOcrData> ParsePurchaseBillAsync(string imagePath)
    {
        var (rawText, confidence) = await ExtractTextAsync(imagePath);

        var ocrData = new PurchaseOcrData
        {
            RawText = rawText,
            Confidence = confidence
        };

        if (string.IsNullOrWhiteSpace(rawText))
            return ocrData;

        var lines = rawText.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                           .Select(l => l.Trim())
                           .ToList();

        // Parse bill number (look for patterns like "Bill No", "Invoice No", etc.)
        ocrData.BillNumber = ExtractBillNumber(lines);

        // Parse date
        ocrData.BillDate = ExtractDate(rawText);

        // Parse total amount
        ocrData.TotalAmount = ExtractTotalAmount(lines);

        // Try to extract supplier name (usually at the top of invoice)
        ocrData.SupplierName = ExtractSupplierName(lines);

        // Parse line items
        ocrData.Items = ExtractLineItems(lines);

        return ocrData;
    }

    private string? ExtractBillNumber(List<string> lines)
    {
        var billPatterns = new[]
        {
            @"(?:Bill|Invoice|Inv|Receipt)\s*(?:No\.?|Number|#)\s*:?\s*([A-Z0-9\-\/]+)",
            @"(?:No\.?|#)\s*:?\s*([A-Z0-9\-\/]+)",
        };

        foreach (var line in lines)
        {
            foreach (var pattern in billPatterns)
            {
                var match = Regex.Match(line, pattern, RegexOptions.IgnoreCase);
                if (match.Success)
                    return match.Groups[1].Value.Trim();
            }
        }

        return null;
    }

    private DateTime? ExtractDate(string text)
    {
        // Common date patterns
        var datePatterns = new[]
        {
            @"(\d{1,2}[-/]\d{1,2}[-/]\d{2,4})",  // DD-MM-YYYY or DD/MM/YYYY
            @"(\d{4}[-/]\d{1,2}[-/]\d{1,2})",    // YYYY-MM-DD
            @"(\d{1,2}\s+(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[a-z]*\s+\d{4})", // DD Mon YYYY
        };

        foreach (var pattern in datePatterns)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
            if (match.Success)
            {
                if (DateTime.TryParse(match.Groups[1].Value, out var date))
                    return date;

                // Try Indian date format (DD-MM-YYYY)
                var formats = new[] { "dd-MM-yyyy", "dd/MM/yyyy", "d-M-yyyy", "d/M/yyyy" };
                if (DateTime.TryParseExact(match.Groups[1].Value, formats, 
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                    return date;
            }
        }

        return null;
    }

    private decimal? ExtractTotalAmount(List<string> lines)
    {
        var totalPatterns = new[]
        {
            @"(?:Grand\s*)?Total\s*:?\s*₹?\s*([\d,]+\.?\d*)",
            @"(?:Net|Final)\s*Amount\s*:?\s*₹?\s*([\d,]+\.?\d*)",
            @"Amount\s*(?:Payable|Due)\s*:?\s*₹?\s*([\d,]+\.?\d*)",
        };

        // Search from bottom up (totals are usually at the end)
        for (int i = lines.Count - 1; i >= 0; i--)
        {
            foreach (var pattern in totalPatterns)
            {
                var match = Regex.Match(lines[i], pattern, RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    var amountStr = match.Groups[1].Value.Replace(",", "");
                    if (decimal.TryParse(amountStr, out var amount))
                        return amount;
                }
            }
        }

        return null;
    }

    private string? ExtractSupplierName(List<string> lines)
    {
        // Supplier name is usually in the first few lines
        // Skip very short lines or lines that look like addresses/numbers
        foreach (var line in lines.Take(5))
        {
            // Skip if line is primarily numbers or very short
            if (line.Length < 5) continue;
            if (Regex.IsMatch(line, @"^\d+$")) continue;
            if (Regex.IsMatch(line, @"^(date|invoice|bill|no\.|#|phone|mobile|gst|email)", RegexOptions.IgnoreCase)) continue;

            // Return first reasonable text line
            return line;
        }

        return null;
    }

    private List<PurchaseItemOcrData> ExtractLineItems(List<string> lines)
    {
        var items = new List<PurchaseItemOcrData>();

        // Pattern to match item lines: Item Name, Qty, Rate, Amount
        // This is a simplified pattern - real invoices vary widely
        var itemPattern = @"^(.+?)\s+(\d+\.?\d*)\s*(?:pcs?|nos?|kg|g|l|ml)?\s+(\d+\.?\d*)\s+(\d+\.?\d*)$";

        foreach (var line in lines)
        {
            var match = Regex.Match(line, itemPattern, RegexOptions.IgnoreCase);
            if (match.Success)
            {
                var item = new PurchaseItemOcrData
                {
                    ItemName = match.Groups[1].Value.Trim(),
                };

                if (decimal.TryParse(match.Groups[2].Value, out var qty))
                    item.Quantity = qty;

                if (decimal.TryParse(match.Groups[3].Value, out var rate))
                    item.Rate = rate;

                if (decimal.TryParse(match.Groups[4].Value, out var amount))
                    item.Amount = amount;

                items.Add(item);
            }
        }

        return items;
    }
}
