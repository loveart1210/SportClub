using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace SportClub.UI.Services
{
    public class ExportService
    {
        public Task ExportToCsvAsync<T>(IEnumerable<T> items, string filePath)
        {
            var sb = new StringBuilder();
            sb.AppendLine("NotImplemented");
            return File.WriteAllTextAsync(filePath, sb.ToString(), Encoding.UTF8);
        }
    }
}

