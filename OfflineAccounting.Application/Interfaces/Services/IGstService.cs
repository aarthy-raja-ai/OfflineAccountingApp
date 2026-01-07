using OfflineAccounting.Domain.Entities;

namespace OfflineAccounting.Application.Interfaces.Services
{
    public interface IGstService
    {
        /// <summary>
        /// Calculates GST breakdown based on source and destination states.
        /// </summary>
        void CalculateGst(InvoiceItem item, string fromState, string toState);
        
        (decimal cgst, decimal sgst, decimal igst, decimal totalTax) CalculateGst(decimal amount, decimal rate, string fromState, string toState);
        
        /// <summary>
        /// Updates invoice totals based on items.
        /// </summary>
        void UpdateInvoiceTotals(Invoice invoice);
    }
}
