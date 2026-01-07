using Microsoft.EntityFrameworkCore;
using OfflineAccounting.Application.DTOs;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Infrastructure.Data;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace OfflineAccounting.Infrastructure.Services
{
    public class GstReportService : IGstReportService
    {
        private readonly AppDbContext _context;

        public GstReportService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Gstr1Report> GenerateGstr1Async(DateTime fromDate, DateTime toDate, int companyId)
        {
            var company = await _context.Companies.FindAsync(companyId);
            
            var invoices = await _context.Invoices
                .Where(i => i.CompanyId == companyId && i.Date >= fromDate && i.Date <= toDate)
                .Include(i => i.Party)
                .Include(i => i.Items)
                .ToListAsync();

            var report = new Gstr1Report
            {
                FromDate = fromDate,
                ToDate = toDate,
                GSTIN = company?.GSTIN ?? "",
                LegalName = company?.LegalName ?? company?.Name ?? "",
                TotalInvoices = invoices.Count
            };

            foreach (var invoice in invoices)
            {
                var taxableValue = invoice.TotalAmount - invoice.TotalTax;
                
                if (!string.IsNullOrEmpty(invoice.Party?.GSTIN))
                {
                    // B2B Supply (registered customer)
                    report.B2BSupplies.Add(new B2BSupply
                    {
                        CustomerGSTIN = invoice.Party.GSTIN,
                        CustomerName = invoice.Party.Name,
                        InvoiceNumber = invoice.InvoiceNumber ?? "",
                        InvoiceDate = invoice.Date,
                        TaxableValue = taxableValue,
                        CGST = invoice.TotalCGST,
                        SGST = invoice.TotalSGST,
                        IGST = invoice.TotalIGST,
                        TotalTax = invoice.TotalTax,
                        InvoiceValue = invoice.TotalAmount
                    });
                }
                else if (invoice.TotalAmount > 250000)
                {
                    // B2C Large Supply (unregistered, amount > 2.5 lakh)
                    report.B2CLargeSupplies.Add(new B2CSupply
                    {
                        PlaceOfSupply = invoice.Party?.State ?? "",
                        InvoiceNumber = invoice.InvoiceNumber ?? "",
                        InvoiceDate = invoice.Date,
                        TaxableValue = taxableValue,
                        CGST = invoice.TotalCGST,
                        SGST = invoice.TotalSGST,
                        IGST = invoice.TotalIGST,
                        TotalTax = invoice.TotalTax
                    });
                }
                else
                {
                    // B2C Small Supply (unregistered, amount <= 2.5 lakh)
                    report.B2CSmallTaxableValue += taxableValue;
                    report.B2CSmallCGST += invoice.TotalCGST;
                    report.B2CSmallSGST += invoice.TotalSGST;
                    report.B2CSmallIGST += invoice.TotalIGST;
                }

                report.TotalTaxableValue += taxableValue;
                report.TotalCGST += invoice.TotalCGST;
                report.TotalSGST += invoice.TotalSGST;
                report.TotalIGST += invoice.TotalIGST;
                report.TotalTax += invoice.TotalTax;
            }

            return report;
        }

        public async Task<Gstr3BReport> GenerateGstr3BAsync(DateTime fromDate, DateTime toDate, int companyId)
        {
            var company = await _context.Companies.FindAsync(companyId);
            
            // Get all invoices (outward supplies)
            var invoices = await _context.Invoices
                .Where(i => i.CompanyId == companyId && i.Date >= fromDate && i.Date <= toDate)
                .ToListAsync();

            // Get all purchases (input tax credit)
            var purchases = await _context.Purchases
                .Where(p => p.CompanyId == companyId && p.Date >= fromDate && p.Date <= toDate)
                .ToListAsync();

            var report = new Gstr3BReport
            {
                FromDate = fromDate,
                ToDate = toDate,
                GSTIN = company?.GSTIN ?? "",
                LegalName = company?.LegalName ?? company?.Name ?? ""
            };

            // 3.1 - Outward supplies
            foreach (var invoice in invoices)
            {
                report.OutwardTaxableSupplies += invoice.TotalAmount - invoice.TotalTax;
                report.OutwardCGST += invoice.TotalCGST;
                report.OutwardSGST += invoice.TotalSGST;
                report.OutwardIGST += invoice.TotalIGST;
            }

            // 4 - Input Tax Credit (from purchases)
            foreach (var purchase in purchases)
            {
                report.ITCFromPurchases += purchase.TotalAmount - purchase.TotalTax;
                report.ITCCGST += purchase.TotalCGST;
                report.ITCSGST += purchase.TotalSGST;
                report.ITCIGST += purchase.TotalIGST;
            }

            // 5 - Net Tax Liability (Output - Input)
            report.NetCGSTPayable = Math.Max(0, report.OutwardCGST - report.ITCCGST);
            report.NetSGSTPayable = Math.Max(0, report.OutwardSGST - report.ITCSGST);
            report.NetIGSTPayable = Math.Max(0, report.OutwardIGST - report.ITCIGST);
            report.TotalTaxPayable = report.NetCGSTPayable + report.NetSGSTPayable + report.NetIGSTPayable;

            return report;
        }

        public async Task<string> ExportGstr1ToJsonAsync(Gstr1Report report, string outputPath)
        {
            return await Task.Run(() =>
            {
                Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
                
                var json = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(outputPath, json);
                
                return outputPath;
            });
        }

        public async Task<string> ExportGstr1ToExcelAsync(Gstr1Report report, string outputPath)
        {
            // Simple CSV export for now (Excel compatible)
            return await Task.Run(() =>
            {
                Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
                
                var csv = "GSTR-1 Report\n";
                csv += $"Period: {report.FromDate:dd-MM-yyyy} to {report.ToDate:dd-MM-yyyy}\n";
                csv += $"GSTIN: {report.GSTIN}\n\n";
                
                csv += "B2B Supplies (Registered Customers)\n";
                csv += "Customer GSTIN,Customer Name,Invoice No,Invoice Date,Taxable Value,CGST,SGST,IGST,Total Tax,Invoice Value\n";
                foreach (var b2b in report.B2BSupplies)
                {
                    csv += $"{b2b.CustomerGSTIN},{b2b.CustomerName},{b2b.InvoiceNumber},{b2b.InvoiceDate:dd-MM-yyyy},{b2b.TaxableValue},{b2b.CGST},{b2b.SGST},{b2b.IGST},{b2b.TotalTax},{b2b.InvoiceValue}\n";
                }
                
                csv += $"\nB2C Large Supplies (> 2.5 Lakh)\n";
                csv += "Place of Supply,Invoice No,Invoice Date,Taxable Value,CGST,SGST,IGST,Total Tax\n";
                foreach (var b2c in report.B2CLargeSupplies)
                {
                    csv += $"{b2c.PlaceOfSupply},{b2c.InvoiceNumber},{b2c.InvoiceDate:dd-MM-yyyy},{b2c.TaxableValue},{b2c.CGST},{b2c.SGST},{b2c.IGST},{b2c.TotalTax}\n";
                }
                
                csv += $"\nB2C Small Supplies Summary\n";
                csv += $"Taxable Value,{report.B2CSmallTaxableValue}\n";
                csv += $"CGST,{report.B2CSmallCGST}\n";
                csv += $"SGST,{report.B2CSmallSGST}\n";
                csv += $"IGST,{report.B2CSmallIGST}\n";
                
                csv += $"\nTotal Summary\n";
                csv += $"Total Taxable Value,{report.TotalTaxableValue}\n";
                csv += $"Total CGST,{report.TotalCGST}\n";
                csv += $"Total SGST,{report.TotalSGST}\n";
                csv += $"Total IGST,{report.TotalIGST}\n";
                csv += $"Total Tax,{report.TotalTax}\n";
                csv += $"Total Invoices,{report.TotalInvoices}\n";
                
                File.WriteAllText(outputPath.Replace(".xlsx", ".csv"), csv);
                return outputPath.Replace(".xlsx", ".csv");
            });
        }

        public async Task<string> ExportGstr3BToExcelAsync(Gstr3BReport report, string outputPath)
        {
            return await Task.Run(() =>
            {
                Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
                
                var csv = "GSTR-3B Summary Report\n";
                csv += $"Period: {report.FromDate:dd-MM-yyyy} to {report.ToDate:dd-MM-yyyy}\n";
                csv += $"GSTIN: {report.GSTIN}\n\n";
                
                csv += "3.1 - Outward Supplies\n";
                csv += $"Taxable Value,{report.OutwardTaxableSupplies}\n";
                csv += $"CGST,{report.OutwardCGST}\n";
                csv += $"SGST,{report.OutwardSGST}\n";
                csv += $"IGST,{report.OutwardIGST}\n\n";
                
                csv += "4 - Eligible Input Tax Credit (from Purchases)\n";
                csv += $"Taxable Value,{report.ITCFromPurchases}\n";
                csv += $"CGST,{report.ITCCGST}\n";
                csv += $"SGST,{report.ITCSGST}\n";
                csv += $"IGST,{report.ITCIGST}\n\n";
                
                csv += "5 - Net Tax Liability\n";
                csv += $"Net CGST Payable,{report.NetCGSTPayable}\n";
                csv += $"Net SGST Payable,{report.NetSGSTPayable}\n";
                csv += $"Net IGST Payable,{report.NetIGSTPayable}\n";
                csv += $"Total Tax Payable,{report.TotalTaxPayable}\n";
                
                File.WriteAllText(outputPath.Replace(".xlsx", ".csv"), csv);
                return outputPath.Replace(".xlsx", ".csv");
            });
        }
    }
}
