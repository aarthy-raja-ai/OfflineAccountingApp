using OfflineAccounting.Domain.Entities;

namespace OfflineAccounting.Application.Interfaces.Services
{
    public interface IDocumentService
    {
        object CreateInvoiceDocument(Invoice invoice, Company company);
        object CreateQuotationDocument(Quotation quotation, Company company);
    }
}
