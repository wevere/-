using System.Windows.Controls;
using System.Windows.Documents;
using Nastiks.Reports;

namespace Nastiks.Services
{
    public sealed class PrintService
    {
        public void Print(ReportDocument report)
        {
            var flowDocument = new FlowDocument
            {
                PagePadding = new System.Windows.Thickness(40)
            };

            flowDocument.Blocks.Add(new Paragraph(new Run(report.Title)) { FontSize = 20, FontWeight = System.Windows.FontWeights.Bold });
            flowDocument.Blocks.Add(new Paragraph(new Run("Период: " + report.PeriodText)));

            foreach (var summary in report.SummaryLines)
            {
                flowDocument.Blocks.Add(new Paragraph(new Run(summary)));
            }

            var table = new Table();
            foreach (var column in report.Columns)
            {
                table.Columns.Add(new TableColumn());
            }

            var group = new TableRowGroup();
            table.RowGroups.Add(group);

            var headerRow = new TableRow();
            foreach (var column in report.Columns)
            {
                headerRow.Cells.Add(new TableCell(new Paragraph(new Run(column))) { FontWeight = System.Windows.FontWeights.SemiBold });
            }

            group.Rows.Add(headerRow);

            foreach (var row in report.Rows)
            {
                var tableRow = new TableRow();
                foreach (var cell in row)
                {
                    tableRow.Cells.Add(new TableCell(new Paragraph(new Run(cell ?? string.Empty))));
                }

                group.Rows.Add(tableRow);
            }

            flowDocument.Blocks.Add(table);

            var printDialog = new PrintDialog();
            if (printDialog.ShowDialog() == true)
            {
                flowDocument.PageHeight = printDialog.PrintableAreaHeight;
                flowDocument.PageWidth = printDialog.PrintableAreaWidth;
                printDialog.PrintDocument(((IDocumentPaginatorSource)flowDocument).DocumentPaginator, report.Title);
            }
        }
    }
}
