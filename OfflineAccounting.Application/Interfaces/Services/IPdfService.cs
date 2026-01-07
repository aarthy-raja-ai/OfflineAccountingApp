using OfflineAccounting.Domain.Entities;
using System.Threading.Tasks;

namespace OfflineAccounting.Application.Interfaces.Services
{
    public interface IPdfService
    {
        /// <summary>
        /// Generates a PDF invoice and saves to the specified path
        /// </summary>
        Task<string> GenerateInvoicePdfAsync(Invoice invoice, Company company, string? outputPath = null);

        /// <summary>
        /// Generates a PDF quotation and saves to the specified path
        /// </summary>
        Task<string> GenerateQuotationPdfAsync(Quotation quotation, Company company, string? outputPath = null);

        /// <summary>
        /// Generates a payment receipt PDF
        /// </summary>
        Task<string> GenerateReceiptPdfAsync(Payment payment, Company company, string? outputPath = null);

        /// <summary>
        /// Opens the PDF in the default viewer
        /// </summary>
        void OpenPdf(string filePath);
    }
}
