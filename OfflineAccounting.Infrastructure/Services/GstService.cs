using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;
using System.Linq;

namespace OfflineAccounting.Infrastructure.Services
{
    public class GstService : IGstService
    {
        public void CalculateGst(InvoiceItem item, string fromState, string toState)
        {
            var (cgst, sgst, igst, _) = CalculateGst(item.Rate * item.Quantity, item.TaxRate, fromState, toState);
            item.CGST = cgst;
            item.SGST = sgst;
            item.IGST = igst;
        }

        public (decimal cgst, decimal sgst, decimal igst, decimal totalTax) CalculateGst(decimal amount, decimal rate, string fromState, string toState)
        {
            decimal totalTax = amount * (rate / 100);
            
            if (string.IsNullOrWhiteSpace(fromState) || string.IsNullOrWhiteSpace(toState))
            {
                return (0, 0, totalTax, totalTax);
            }

            bool isIntraState = fromState.Equals(toState, System.StringComparison.OrdinalIgnoreCase);

            if (isIntraState)
            {
                return (totalTax / 2, totalTax / 2, 0, totalTax);
            }
            else
            {
                return (0, 0, totalTax, totalTax);
            }
        }

        public void UpdateInvoiceTotals(Invoice invoice)
        {
            invoice.TotalCGST = invoice.Items.Sum(i => i.CGST);
            invoice.TotalSGST = invoice.Items.Sum(i => i.SGST);
            invoice.TotalIGST = invoice.Items.Sum(i => i.IGST);
            invoice.TotalTax = invoice.TotalCGST + invoice.TotalSGST + invoice.TotalIGST;
            invoice.TotalAmount = invoice.Items.Sum(i => i.Total);
            invoice.BalanceAmount = invoice.TotalAmount - invoice.PaidAmount;
        }
    }
}
