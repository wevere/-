using System.IO;
using System.Text;
using Nastiks.Reports;

namespace Nastiks.Services
{
    public sealed class CsvExportService
    {
        public void Export(string path, ReportDocument report)
        {
            using (var writer = new StreamWriter(path, false, new UTF8Encoding(true)))
            {
                writer.WriteLine(report.Title);
                writer.WriteLine(report.PeriodText);
                foreach (var summary in report.SummaryLines)
                {
                    writer.WriteLine(summary);
                }

                writer.WriteLine();
                writer.WriteLine(string.Join(";", report.Columns));
                foreach (var row in report.Rows)
                {
                    writer.WriteLine(string.Join(";", row));
                }
            }
        }
    }
}
