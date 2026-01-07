using OfflineAccounting.Domain.Entities;
using System;
using System.Collections.Generic;

namespace OfflineAccounting.Application.DTOs
{
    /// <summary>
    /// GSTR-1: Outward Supplies Summary
    /// </summary>
    public class Gstr1Report
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public string GSTIN { get; set; } = string.Empty;
        public string LegalName { get; set; } = string.Empty;
        
        // B2B Supplies (to registered businesses)
        public List<B2BSupply> B2BSupplies { get; set; } = new();
        
        // B2C Large Supplies (to unregistered, amount > 2.5 lakh)
        public List<B2CSupply> B2CLargeSupplies { get; set; } = new();
        
        // B2C Small Supplies (to unregistered, amount <= 2.5 lakh)
        public decimal B2CSmallTaxableValue { get; set; }
        public decimal B2CSmallCGST { get; set; }
        public decimal B2CSmallSGST { get; set; }
        public decimal B2CSmallIGST { get; set; }
        
        // Summary
        public decimal TotalTaxableValue { get; set; }
        public decimal TotalCGST { get; set; }
        public decimal TotalSGST { get; set; }
        public decimal TotalIGST { get; set; }
        public decimal TotalTax { get; set; }
        public int TotalInvoices { get; set; }
    }

    public class B2BSupply
    {
        public string CustomerGSTIN { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime InvoiceDate { get; set; }
        public decimal TaxableValue { get; set; }
        public decimal CGST { get; set; }
        public decimal SGST { get; set; }
        public decimal IGST { get; set; }
        public decimal TotalTax { get; set; }
        public decimal InvoiceValue { get; set; }
    }

    public class B2CSupply
    {
        public string PlaceOfSupply { get; set; } = string.Empty;
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime InvoiceDate { get; set; }
        public decimal TaxableValue { get; set; }
        public decimal CGST { get; set; }
        public decimal SGST { get; set; }
        public decimal IGST { get; set; }
        public decimal TotalTax { get; set; }
    }

    /// <summary>
    /// GSTR-3B: Summary Return
    /// </summary>
    public class Gstr3BReport
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public string GSTIN { get; set; } = string.Empty;
        public string LegalName { get; set; } = string.Empty;

        // 3.1 - Outward supplies
        public decimal OutwardTaxableSupplies { get; set; }
        public decimal OutwardSGST { get; set; }
        public decimal OutwardCGST { get; set; }
        public decimal OutwardIGST { get; set; }

        // 3.2 - Inward supplies (reverse charge)
        public decimal InwardReverseCharge { get; set; }
        public decimal InwardRCSGST { get; set; }
        public decimal InwardRCCGST { get; set; }
        public decimal InwardRCIGST { get; set; }

        // 4 - Eligible ITC (from purchases)
        public decimal ITCFromPurchases { get; set; }
        public decimal ITCSGST { get; set; }
        public decimal ITCCGST { get; set; }
        public decimal ITCIGST { get; set; }

        // 5 - Net Tax Liability
        public decimal NetSGSTPayable { get; set; }
        public decimal NetCGSTPayable { get; set; }
        public decimal NetIGSTPayable { get; set; }
        public decimal TotalTaxPayable { get; set; }
    }
}
