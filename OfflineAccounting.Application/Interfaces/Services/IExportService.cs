using System.Collections.Generic;
using System.Threading.Tasks;

namespace OfflineAccounting.Application.Interfaces.Services
{
    public interface IExportService
    {
        Task ExportToCsvAsync<T>(IEnumerable<T> data, string filePath);
        // Placeholder for Excel if needed, though CSV is often sufficient and easier to implement without heavy dependencies
    }
}
