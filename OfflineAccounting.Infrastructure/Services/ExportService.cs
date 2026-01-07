using OfflineAccounting.Application.Interfaces.Services;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace OfflineAccounting.Infrastructure.Services
{
    public class ExportService : IExportService
    {
        public async Task ExportToCsvAsync<T>(IEnumerable<T> data, string filePath)
        {
            var sb = new StringBuilder();
            var properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);
            
            // Header
            sb.AppendLine(string.Join(",", properties.Select(p => p.Name)));

            // Rows
            foreach (var item in data)
            {
                var row = properties.Select(p => {
                    var value = p.GetValue(item);
                    return value != null ? $"\"{value.ToString()?.Replace("\"", "\"\"")}\"" : "";
                });
                sb.AppendLine(string.Join(",", row));
            }

            await File.WriteAllTextAsync(filePath, sb.ToString(), Encoding.UTF8);
        }
    }
}
