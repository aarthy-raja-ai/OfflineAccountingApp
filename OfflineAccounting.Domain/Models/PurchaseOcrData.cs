namespace OfflineAccounting.Domain.Models;

/// <summary>
/// Represents OCR-extracted data from a purchase bill/invoice
/// </summary>
public class PurchaseOcrData
{
    /// <summary>
    /// Extracted supplier/vendor name
    /// </summary>
    public string? SupplierName { get; set; }

    /// <summary>
    /// Bill/Invoice number
    /// </summary>
    public string? BillNumber { get; set; }

    /// <summary>
    /// Bill date (if detected)
    /// </summary>
    public DateTime? BillDate { get; set; }

    /// <summary>
    /// Total amount from invoice
    /// </summary>
    public decimal? TotalAmount { get; set; }

    /// <summary>
    /// Raw extracted text for reference
    /// </summary>
    public string RawText { get; set; } = string.Empty;

    /// <summary>
    /// Extracted line items
    /// </summary>
    public List<PurchaseItemOcrData> Items { get; set; } = new();

    /// <summary>
    /// Confidence score (0-1)
    /// </summary>
    public double Confidence { get; set; }
}

/// <summary>
/// Represents an extracted line item from purchase bill OCR
/// </summary>
public class PurchaseItemOcrData
{
    public string? ItemName { get; set; }
    public decimal? Quantity { get; set; }
    public string? Unit { get; set; }
    public decimal? Rate { get; set; }
    public decimal? Amount { get; set; }
}
