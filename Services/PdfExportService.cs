using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Nastiks.Reports;

namespace Nastiks.Services
{
    public sealed class PdfExportService
    {
        private const double PageWidth = 595;
        private const double PageHeight = 842;

        public void Export(string path, ReportDocument report)
        {
            var pages = RenderPages(report);
            WritePdf(path, pages);
        }

        private static IList<byte[]> RenderPages(ReportDocument report)
        {
            var pages = new List<byte[]>();
            const int rowsPerPage = 24;
            var totalPages = Math.Max(1, (int)Math.Ceiling(report.Rows.Count / (double)rowsPerPage));

            for (var pageIndex = 0; pageIndex < totalPages; pageIndex++)
            {
                var visual = new DrawingVisual();
                using (var drawingContext = visual.RenderOpen())
                {
                    drawingContext.DrawRectangle(Brushes.White, null, new Rect(0, 0, PageWidth, PageHeight));
                    DrawHeader(drawingContext, report, pageIndex + 1, totalPages);
                    DrawTable(drawingContext, report, pageIndex, rowsPerPage);
                }

                var bitmap = new RenderTargetBitmap((int)PageWidth * 2, (int)PageHeight * 2, 192, 192, PixelFormats.Pbgra32);
                bitmap.Render(visual);
                var encoder = new JpegBitmapEncoder { QualityLevel = 88 };
                encoder.Frames.Add(BitmapFrame.Create(bitmap));

                using (var stream = new MemoryStream())
                {
                    encoder.Save(stream);
                    pages.Add(stream.ToArray());
                }
            }

            return pages;
        }

        private static void DrawHeader(DrawingContext drawingContext, ReportDocument report, int pageNumber, int totalPages)
        {
            DrawText(drawingContext, report.Title, 28, FontWeights.Bold, 40, 32);
            DrawText(drawingContext, "Тип: " + report.ReportKind, 13, FontWeights.Normal, 40, 74);
            DrawText(drawingContext, "Период: " + report.PeriodText, 13, FontWeights.Normal, 40, 96);
            DrawText(drawingContext, string.Format("Стр. {0}/{1}", pageNumber, totalPages), 11, FontWeights.Normal, 490, 96);

            var summaryY = 122.0;
            foreach (var summary in report.SummaryLines)
            {
                DrawText(drawingContext, summary, 12, FontWeights.Normal, 40, summaryY);
                summaryY += 18;
            }
        }

        private static void DrawTable(DrawingContext drawingContext, ReportDocument report, int pageIndex, int rowsPerPage)
        {
            var startY = 190.0;
            var rowHeight = 24.0;
            var columns = report.Columns.Count == 0 ? 1 : report.Columns.Count;
            var colWidth = 500.0 / columns;

            drawingContext.DrawRectangle(new SolidColorBrush(Color.FromRgb(225, 235, 243)), null, new Rect(40, startY, 500, rowHeight));
            for (var i = 0; i < report.Columns.Count; i++)
            {
                DrawText(drawingContext, report.Columns[i], 11, FontWeights.SemiBold, 45 + (i * colWidth), startY + 4, colWidth - 8);
            }

            var rowStart = pageIndex * rowsPerPage;
            var rowEnd = Math.Min(rowStart + rowsPerPage, report.Rows.Count);
            var currentY = startY + rowHeight;

            for (var rowIndex = rowStart; rowIndex < rowEnd; rowIndex++)
            {
                var fill = rowIndex % 2 == 0 ? Brushes.White : new SolidColorBrush(Color.FromRgb(248, 250, 252));
                drawingContext.DrawRectangle(fill, new Pen(new SolidColorBrush(Color.FromRgb(220, 225, 229)), 0.5), new Rect(40, currentY, 500, rowHeight));

                var row = report.Rows[rowIndex];
                for (var columnIndex = 0; columnIndex < row.Length; columnIndex++)
                {
                    DrawText(drawingContext, row[columnIndex], 10, FontWeights.Normal, 45 + (columnIndex * colWidth), currentY + 4, colWidth - 8);
                }

                currentY += rowHeight;
            }
        }

        private static void DrawText(DrawingContext drawingContext, string text, double size, FontWeight weight, double x, double y, double width = 500)
        {
            var formattedText = new FormattedText(
                text ?? string.Empty,
                CultureInfo.GetCultureInfo("ru-RU"),
                FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, weight, FontStretches.Normal),
                size,
                Brushes.Black,
                1.0);

            if (formattedText.Width > width)
            {
                formattedText.MaxTextWidth = width;
                formattedText.Trimming = TextTrimming.CharacterEllipsis;
            }

            drawingContext.DrawText(formattedText, new Point(x, y));
        }

        private static void WritePdf(string path, IList<byte[]> pages)
        {
            using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write))
            {
                var offsets = new List<long> { 0 };
                WriteAscii(stream, "%PDF-1.4\n");

                offsets.Add(stream.Position);
                WriteObject(stream, 1, "<< /Type /Catalog /Pages 2 0 R >>");

                var kidsBuilder = new StringBuilder();
                for (var i = 0; i < pages.Count; i++)
                {
                    kidsBuilder.AppendFormat("{0} 0 R ", 3 + (i * 3));
                }

                offsets.Add(stream.Position);
                WriteObject(stream, 2, string.Format("<< /Type /Pages /Count {0} /Kids [{1}] >>", pages.Count, kidsBuilder));

                for (var i = 0; i < pages.Count; i++)
                {
                    var pageObjectNumber = 3 + (i * 3);
                    var contentObjectNumber = 4 + (i * 3);
                    var imageObjectNumber = 5 + (i * 3);
                    var imageName = "/Im" + (i + 1);
                    var content = string.Format(CultureInfo.InvariantCulture, "q {0} 0 0 {1} 0 0 cm {2} Do Q", PageWidth, PageHeight, imageName);

                    offsets.Add(stream.Position);
                    WriteObject(
                        stream,
                        pageObjectNumber,
                        string.Format(
                            CultureInfo.InvariantCulture,
                            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {0} {1}] /Resources << /XObject << {2} {3} 0 R >> >> /Contents {4} 0 R >>",
                            PageWidth,
                            PageHeight,
                            imageName,
                            imageObjectNumber,
                            contentObjectNumber));

                    offsets.Add(stream.Position);
                    WriteStreamObject(stream, contentObjectNumber, Encoding.ASCII.GetBytes(content));

                    offsets.Add(stream.Position);
                    WriteBinaryStreamObject(
                        stream,
                        imageObjectNumber,
                        string.Format(
                            CultureInfo.InvariantCulture,
                            "<< /Type /XObject /Subtype /Image /Width {0} /Height {1} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {2} >>",
                            (int)PageWidth * 2,
                            (int)PageHeight * 2,
                            pages[i].Length),
                        pages[i]);
                }

                var xrefPosition = stream.Position;
                WriteAscii(stream, "xref\n");
                WriteAscii(stream, string.Format(CultureInfo.InvariantCulture, "0 {0}\n", offsets.Count));
                WriteAscii(stream, "0000000000 65535 f \n");
                for (var i = 1; i < offsets.Count; i++)
                {
                    WriteAscii(stream, string.Format(CultureInfo.InvariantCulture, "{0:0000000000} 00000 n \n", offsets[i]));
                }

                WriteAscii(stream, "trailer\n");
                WriteAscii(stream, string.Format(CultureInfo.InvariantCulture, "<< /Size {0} /Root 1 0 R >>\n", offsets.Count));
                WriteAscii(stream, "startxref\n");
                WriteAscii(stream, xrefPosition.ToString(CultureInfo.InvariantCulture) + "\n");
                WriteAscii(stream, "%%EOF");
            }
        }

        private static void WriteObject(Stream stream, int objectNumber, string content)
        {
            WriteAscii(stream, string.Format(CultureInfo.InvariantCulture, "{0} 0 obj\n{1}\nendobj\n", objectNumber, content));
        }

        private static void WriteStreamObject(Stream stream, int objectNumber, byte[] content)
        {
            WriteAscii(stream, string.Format(CultureInfo.InvariantCulture, "{0} 0 obj\n<< /Length {1} >>\nstream\n", objectNumber, content.Length));
            stream.Write(content, 0, content.Length);
            WriteAscii(stream, "\nendstream\nendobj\n");
        }

        private static void WriteBinaryStreamObject(Stream stream, int objectNumber, string header, byte[] content)
        {
            WriteAscii(stream, string.Format(CultureInfo.InvariantCulture, "{0} 0 obj\n{1}\nstream\n", objectNumber, header));
            stream.Write(content, 0, content.Length);
            WriteAscii(stream, "\nendstream\nendobj\n");
        }

        private static void WriteAscii(Stream stream, string text)
        {
            var bytes = Encoding.ASCII.GetBytes(text);
            stream.Write(bytes, 0, bytes.Length);
        }
    }
}
