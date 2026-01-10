using OfflineAccounting.Domain.Models;

namespace OfflineAccounting.Application.Interfaces.Services;

/// <summary>
/// Service for OCR (Optical Character Recognition) operations
/// </summary>
public interface IOcrService
{
    /// <summary>
    /// Checks if OCR is available on the current system
    /// </summary>
    Task<bool> IsOcrAvailableAsync();

    /// <summary>
    /// Extracts text from an image file
    /// </summary>
    /// <param name="imagePath">Path to the image file</param>
    /// <returns>Extracted text and confidence score</returns>
    Task<(string Text, double Confidence)> ExtractTextAsync(string imagePath);

    /// <summary>
    /// Parses a purchase bill image and extracts structured data
    /// </summary>
    /// <param name="imagePath">Path to the invoice/bill image</param>
    /// <returns>Parsed purchase data</returns>
    Task<PurchaseOcrData> ParsePurchaseBillAsync(string imagePath);
}
