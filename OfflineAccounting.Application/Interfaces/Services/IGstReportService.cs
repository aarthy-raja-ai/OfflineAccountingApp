using OfflineAccounting.Application.DTOs;
using System;
using System.Threading.Tasks;

namespace OfflineAccounting.Application.Interfaces.Services
{
    public interface IGstReportService
    {
        /// <summary>
        /// Generate GSTR-1 report (Outward Supplies)
        /// </summary>
        Task<Gstr1Report> GenerateGstr1Async(DateTime fromDate, DateTime toDate, int companyId);

        /// <summary>
        /// Generate GSTR-3B report (Summary Return)
        /// </summary>
        Task<Gstr3BReport> GenerateGstr3BAsync(DateTime fromDate, DateTime toDate, int companyId);

        /// <summary>
        /// Export GSTR-1 to JSON for GST portal upload
        /// </summary>
        Task<string> ExportGstr1ToJsonAsync(Gstr1Report report, string outputPath);

        /// <summary>
        /// Export report to Excel
        /// </summary>
        Task<string> ExportGstr1ToExcelAsync(Gstr1Report report, string outputPath);
        Task<string> ExportGstr3BToExcelAsync(Gstr3BReport report, string outputPath);
    }
}
