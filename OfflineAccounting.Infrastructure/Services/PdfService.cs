using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace OfflineAccounting.Infrastructure.Services
{
    public class PdfService : IPdfService
    {
        static PdfService()
        {
            // Set QuestPDF license (Community license is free)
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public Task<string> GenerateInvoicePdfAsync(Invoice invoice, Company company, string? outputPath = null)
        {
            return Task.Run(() =>
            {
                var fileName = $"Invoice_{invoice.InvoiceNumber}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                var filePath = outputPath ?? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "Ledgerly", "Invoices", fileName);

                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

                Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(30);
                        page.DefaultTextStyle(x => x.FontSize(10));

                        page.Header().Element(c => ComposeHeader(c, company, "TAX INVOICE"));
                        page.Content().Element(c => ComposeInvoiceContent(c, invoice, company));
                        page.Footer().Element(c => ComposeFooter(c, company));
                    });
                }).GeneratePdf(filePath);

                return filePath;
            });
        }

        public Task<string> GenerateQuotationPdfAsync(Quotation quotation, Company company, string? outputPath = null)
        {
            return Task.Run(() =>
            {
                var fileName = $"Quotation_{quotation.QuotationNumber}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                var filePath = outputPath ?? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "Ledgerly", "Quotations", fileName);

                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

                Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(30);
                        page.DefaultTextStyle(x => x.FontSize(10));

                        page.Header().Element(c => ComposeHeader(c, company, "QUOTATION"));
                        page.Content().Element(c => ComposeQuotationContent(c, quotation, company));
                        page.Footer().Element(c => ComposeFooter(c, company));
                    });
                }).GeneratePdf(filePath);

                return filePath;
            });
        }

        public Task<string> GenerateReceiptPdfAsync(Payment payment, Company company, string? outputPath = null)
        {
            return Task.Run(() =>
            {
                var fileName = $"Receipt_{payment.Id}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                var filePath = outputPath ?? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "Ledgerly", "Receipts", fileName);

                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

                Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A5);
                        page.Margin(25);
                        page.DefaultTextStyle(x => x.FontSize(10));

                        page.Header().Element(c => ComposeHeader(c, company, "PAYMENT RECEIPT"));
                        page.Content().Element(c => ComposeReceiptContent(c, payment, company));
                        page.Footer().Element(c => ComposeFooter(c, company));
                    });
                }).GeneratePdf(filePath);

                return filePath;
            });
        }

        public void OpenPdf(string filePath)
        {
            if (File.Exists(filePath))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = filePath,
                    UseShellExecute = true
                });
            }
        }

        #region Header & Footer

        private void ComposeHeader(IContainer container, Company company, string documentTitle)
        {
            container.Column(column =>
            {
                column.Item().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text(company.Name).FontSize(20).Bold().FontColor(Colors.Blue.Darken2);
                        if (!string.IsNullOrEmpty(company.Address))
                            col.Item().Text(company.Address).FontSize(9).FontColor(Colors.Grey.Darken1);
                        if (!string.IsNullOrEmpty(company.State))
                            col.Item().Text(company.State).FontSize(9).FontColor(Colors.Grey.Darken1);
                        if (!string.IsNullOrEmpty(company.GSTIN))
                            col.Item().Text($"GSTIN: {company.GSTIN}").FontSize(9).Bold();
                        if (!string.IsNullOrEmpty(company.PhoneNumber))
                            col.Item().Text($"Phone: {company.PhoneNumber}").FontSize(9);
                    });

                    row.ConstantItem(150).AlignRight().Column(col =>
                    {
                        col.Item().Background(Colors.Blue.Darken2).Padding(10).AlignCenter()
                            .Text(documentTitle).FontSize(14).Bold().FontColor(Colors.White);
                    });
                });

                column.Item().PaddingVertical(10).LineHorizontal(2).LineColor(Colors.Blue.Darken2);
            });
        }

        private void ComposeFooter(IContainer container, Company company)
        {
            container.Column(column =>
            {
                column.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                column.Item().PaddingTop(5).Row(row =>
                {
                    row.RelativeItem().Text(text =>
                    {
                        text.Span("Generated by Ledgerly | ").FontSize(8).FontColor(Colors.Grey.Darken1);
                        text.Span(DateTime.Now.ToString("dd-MM-yyyy HH:mm")).FontSize(8).FontColor(Colors.Grey.Darken1);
                    });
                    row.RelativeItem().AlignRight().Text(text =>
                    {
                        text.Span("Page ").FontSize(8);
                        text.CurrentPageNumber().FontSize(8);
                        text.Span(" of ").FontSize(8);
                        text.TotalPages().FontSize(8);
                    });
                });
            });
        }

        #endregion

        #region Invoice Content

        private void ComposeInvoiceContent(IContainer container, Invoice invoice, Company company)
        {
            container.Column(column =>
            {
                // Invoice Details & Party Info
                column.Item().Row(row =>
                {
                    row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten1).Padding(10).Column(col =>
                    {
                        col.Item().Text("Bill To:").Bold().FontSize(11);
                        col.Item().Text(invoice.Party?.Name ?? "N/A").Bold();
                        col.Item().Text(invoice.Party?.Address ?? "").FontSize(9);
                        col.Item().Text($"State: {invoice.Party?.State ?? "N/A"}").FontSize(9);
                        if (!string.IsNullOrEmpty(invoice.Party?.GSTIN))
                            col.Item().Text($"GSTIN: {invoice.Party.GSTIN}").FontSize(9);
                    });

                    row.ConstantItem(20);

                    row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten1).Padding(10).Column(col =>
                    {
                        col.Item().Text("Invoice Details:").Bold().FontSize(11);
                        col.Item().Text($"Invoice No: {invoice.InvoiceNumber}").FontSize(10);
                        col.Item().Text($"Date: {invoice.Date:dd-MM-yyyy}").FontSize(10);
                        col.Item().Text($"Payment: {invoice.PaymentMode ?? "Credit"}").FontSize(10);
                        col.Item().Text($"Place of Supply: {invoice.Party?.State ?? company.State}").FontSize(9);
                    });
                });

                column.Item().PaddingVertical(15);

                // Items Table
                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(30);  // #
                        columns.RelativeColumn(3);   // Item
                        columns.RelativeColumn(1);   // HSN
                        columns.RelativeColumn(1);   // Qty
                        columns.RelativeColumn(1);   // Rate
                        columns.RelativeColumn(1);   // Tax
                        columns.RelativeColumn(1.2f); // Total
                    });

                    // Header
                    table.Header(header =>
                    {
                        header.Cell().Background(Colors.Blue.Darken2).Padding(5).Text("#").Bold().FontColor(Colors.White);
                        header.Cell().Background(Colors.Blue.Darken2).Padding(5).Text("Item Description").Bold().FontColor(Colors.White);
                        header.Cell().Background(Colors.Blue.Darken2).Padding(5).Text("HSN").Bold().FontColor(Colors.White);
                        header.Cell().Background(Colors.Blue.Darken2).Padding(5).AlignRight().Text("Qty").Bold().FontColor(Colors.White);
                        header.Cell().Background(Colors.Blue.Darken2).Padding(5).AlignRight().Text("Rate").Bold().FontColor(Colors.White);
                        header.Cell().Background(Colors.Blue.Darken2).Padding(5).AlignRight().Text("Tax").Bold().FontColor(Colors.White);
                        header.Cell().Background(Colors.Blue.Darken2).Padding(5).AlignRight().Text("Total").Bold().FontColor(Colors.White);
                    });

                    // Items
                    var items = invoice.Items?.ToList() ?? new System.Collections.Generic.List<InvoiceItem>();
                    for (int i = 0; i < items.Count; i++)
                    {
                        var item = items[i];
                        var bgColor = i % 2 == 0 ? Colors.White : Colors.Grey.Lighten4;

                        table.Cell().Background(bgColor).Padding(5).Text((i + 1).ToString());
                        table.Cell().Background(bgColor).Padding(5).Text(item.ItemName ?? "");
                        table.Cell().Background(bgColor).Padding(5).Text(item.Item?.HSNCode ?? "");
                        table.Cell().Background(bgColor).Padding(5).AlignRight().Text(item.Quantity.ToString("N2"));
                        table.Cell().Background(bgColor).Padding(5).AlignRight().Text($"₹{item.Rate:N2}");
                        table.Cell().Background(bgColor).Padding(5).AlignRight().Text($"₹{item.TaxAmount:N2}");
                        table.Cell().Background(bgColor).Padding(5).AlignRight().Text($"₹{item.Total:N2}");
                    }
                });

                column.Item().PaddingVertical(10);

                // Totals
                column.Item().AlignRight().Width(250).Border(1).BorderColor(Colors.Grey.Lighten1).Column(totalCol =>
                {
                    totalCol.Item().Background(Colors.Grey.Lighten3).Padding(8).Row(row =>
                    {
                        row.RelativeItem().Text("Subtotal:");
                        row.RelativeItem().AlignRight().Text($"₹{(invoice.TotalAmount - invoice.TotalTax):N2}");
                    });

                    if (invoice.TotalCGST > 0)
                    {
                        totalCol.Item().Padding(8).Row(row =>
                        {
                            row.RelativeItem().Text("CGST:");
                            row.RelativeItem().AlignRight().Text($"₹{invoice.TotalCGST:N2}");
                        });
                        totalCol.Item().Padding(8).Row(row =>
                        {
                            row.RelativeItem().Text("SGST:");
                            row.RelativeItem().AlignRight().Text($"₹{invoice.TotalSGST:N2}");
                        });
                    }

                    if (invoice.TotalIGST > 0)
                    {
                        totalCol.Item().Padding(8).Row(row =>
                        {
                            row.RelativeItem().Text("IGST:");
                            row.RelativeItem().AlignRight().Text($"₹{invoice.TotalIGST:N2}");
                        });
                    }

                    totalCol.Item().Background(Colors.Blue.Darken2).Padding(10).Row(row =>
                    {
                        row.RelativeItem().Text("Grand Total:").Bold().FontColor(Colors.White);
                        row.RelativeItem().AlignRight().Text($"₹{invoice.TotalAmount:N2}").Bold().FontSize(14).FontColor(Colors.White);
                    });

                    totalCol.Item().Padding(8).Row(row =>
                    {
                        row.RelativeItem().Text("Paid Amount:");
                        row.RelativeItem().AlignRight().Text($"₹{invoice.PaidAmount:N2}").FontColor(Colors.Green.Darken1);
                    });

                    if (invoice.BalanceAmount > 0)
                    {
                        totalCol.Item().Background(Colors.Red.Lighten4).Padding(8).Row(row =>
                        {
                            row.RelativeItem().Text("Balance Due:").Bold();
                            row.RelativeItem().AlignRight().Text($"₹{invoice.BalanceAmount:N2}").Bold().FontColor(Colors.Red.Darken1);
                        });
                    }
                });

                column.Item().PaddingVertical(15);

                // Terms & Signature
                column.Item().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("Terms & Conditions:").Bold().FontSize(10);
                        col.Item().Text(company.CustomTerms ?? "1. Goods once sold will not be taken back.\n2. Payment due within 30 days.\n3. Subject to jurisdiction.").FontSize(8).FontColor(Colors.Grey.Darken1);
                    });

                    row.ConstantItem(150).AlignRight().Column(col =>
                    {
                        col.Item().AlignCenter().Text($"For {company.Name}").FontSize(9);
                        col.Item().PaddingTop(40).AlignCenter().LineHorizontal(1);
                        col.Item().AlignCenter().Text("Authorized Signatory").FontSize(9);
                    });
                });
            });
        }

        #endregion

        #region Quotation Content

        private void ComposeQuotationContent(IContainer container, Quotation quotation, Company company)
        {
            container.Column(column =>
            {
                column.Item().Row(row =>
                {
                    row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten1).Padding(10).Column(col =>
                    {
                        col.Item().Text("To:").Bold().FontSize(11);
                        col.Item().Text(quotation.Party?.Name ?? "N/A").Bold();
                        col.Item().Text(quotation.Party?.Address ?? "").FontSize(9);
                    });

                    row.ConstantItem(20);

                    row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten1).Padding(10).Column(col =>
                    {
                        col.Item().Text("Quotation Details:").Bold().FontSize(11);
                        col.Item().Text($"Quotation No: {quotation.QuotationNumber}").FontSize(10);
                        col.Item().Text($"Date: {quotation.Date:dd-MM-yyyy}").FontSize(10);
                        col.Item().Text($"Valid Until: {quotation.ValidUntil:dd-MM-yyyy}").FontSize(10);
                    });
                });

                column.Item().PaddingVertical(15);

                // Items Table
                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(30);
                        columns.RelativeColumn(3);
                        columns.RelativeColumn(1);
                        columns.RelativeColumn(1);
                        columns.RelativeColumn(1.2f);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Background(Colors.Blue.Darken2).Padding(5).Text("#").Bold().FontColor(Colors.White);
                        header.Cell().Background(Colors.Blue.Darken2).Padding(5).Text("Item Description").Bold().FontColor(Colors.White);
                        header.Cell().Background(Colors.Blue.Darken2).Padding(5).AlignRight().Text("Qty").Bold().FontColor(Colors.White);
                        header.Cell().Background(Colors.Blue.Darken2).Padding(5).AlignRight().Text("Rate").Bold().FontColor(Colors.White);
                        header.Cell().Background(Colors.Blue.Darken2).Padding(5).AlignRight().Text("Total").Bold().FontColor(Colors.White);
                    });

                    var items = quotation.Items?.ToList() ?? new System.Collections.Generic.List<QuotationItem>();
                    for (int i = 0; i < items.Count; i++)
                    {
                        var item = items[i];
                        var bgColor = i % 2 == 0 ? Colors.White : Colors.Grey.Lighten4;

                        table.Cell().Background(bgColor).Padding(5).Text((i + 1).ToString());
                        table.Cell().Background(bgColor).Padding(5).Text(item.ItemName ?? "");
                        table.Cell().Background(bgColor).Padding(5).AlignRight().Text(item.Quantity.ToString("N2"));
                        table.Cell().Background(bgColor).Padding(5).AlignRight().Text($"₹{item.Rate:N2}");
                        table.Cell().Background(bgColor).Padding(5).AlignRight().Text($"₹{item.Total:N2}");
                    }
                });

                column.Item().PaddingVertical(10);

                column.Item().AlignRight().Width(200).Background(Colors.Blue.Darken2).Padding(12).Row(row =>
                {
                    row.RelativeItem().Text("Total Amount:").Bold().FontColor(Colors.White);
                    row.RelativeItem().AlignRight().Text($"₹{quotation.TotalAmount:N2}").Bold().FontSize(14).FontColor(Colors.White);
                });
            });
        }

        #endregion

        #region Receipt Content

        private void ComposeReceiptContent(IContainer container, Payment payment, Company company)
        {
            container.Column(column =>
            {
                column.Item().AlignCenter().Text($"Receipt #{payment.Id}").FontSize(16).Bold();
                column.Item().PaddingVertical(15);

                column.Item().Border(1).BorderColor(Colors.Grey.Lighten1).Padding(15).Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("Received From:").Bold();
                        row.RelativeItem().Text(payment.Party?.Name ?? "N/A");
                    });
                    col.Item().PaddingVertical(5);
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("Date:").Bold();
                        row.RelativeItem().Text(payment.Date.ToString("dd-MM-yyyy"));
                    });
                    col.Item().PaddingVertical(5);
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("Payment Mode:").Bold();
                        row.RelativeItem().Text(payment.Mode ?? "Cash");
                    });
                    if (!string.IsNullOrEmpty(payment.ReferenceNumber))
                    {
                        col.Item().PaddingVertical(5);
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Text("Reference:").Bold();
                            row.RelativeItem().Text(payment.ReferenceNumber);
                        });
                    }
                });

                column.Item().PaddingVertical(15);

                column.Item().Background(Colors.Green.Darken1).Padding(15).AlignCenter().Column(col =>
                {
                    col.Item().Text("Amount Received").FontColor(Colors.White);
                    col.Item().Text($"₹{payment.Amount:N2}").FontSize(24).Bold().FontColor(Colors.White);
                });

                column.Item().PaddingVertical(15);
                column.Item().AlignCenter().Text("Thank you for your payment!").FontSize(11).Italic();
            });
        }

        #endregion
    }
}
