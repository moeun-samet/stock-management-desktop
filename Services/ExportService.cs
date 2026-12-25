using System.Windows;
using ClosedXML.Excel;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.Win32;

namespace StockManagement.Desktop.Services;

public static class ExportService
{
    public static void ExportToExcel(string title, string[] headers, List<string[]> rows, string defaultFileName)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            FileName = $"{defaultFileName}.xlsx"
        };
        if (dialog.ShowDialog() != true) return;

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(title.Length > 31 ? title[..31] : title);

        // Title Banner
        ws.Cell(1, 1).Value = $"StockFlow — {title}";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 15;
        ws.Cell(1, 1).Style.Font.FontColor = XLColor.FromHtml("#0F172A");
        ws.Range(1, 1, 1, headers.Length).Merge();

        ws.Cell(2, 1).Value = $"Generated: {DateTime.Now:yyyy-MM-dd HH:mm}";
        ws.Cell(2, 1).Style.Font.FontSize = 10;
        ws.Cell(2, 1).Style.Font.FontColor = XLColor.FromHtml("#64748B");
        ws.Range(2, 1, 2, headers.Length).Merge();

        // Header Row (row 4)
        for (var c = 0; c < headers.Length; c++)
        {
            var cell = ws.Cell(4, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#4F46E5");
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#4338CA");
        }

        // Data Rows
        for (var r = 0; r < rows.Count; r++)
        {
            var row = rows[r];
            var isAlt = r % 2 == 1;
            for (var c = 0; c < headers.Length; c++)
            {
                var cell = ws.Cell(r + 5, c + 1);
                var val = c < row.Length ? row[c] : string.Empty;
                if (decimal.TryParse(val, out var num))
                    cell.Value = num;
                else
                    cell.Value = val;

                if (isAlt)
                    cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#F8FAFC");

                cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.BottomBorderColor = XLColor.FromHtml("#E2E8F0");
            }
        }

        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(4);
        wb.SaveAs(dialog.FileName);

        MessageBox.Show($"Exported {rows.Count} rows to Excel:\n{dialog.FileName}", "Excel Export Complete", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public static void ExportToWord(string title, string[] headers, List<string[]> rows, string defaultFileName)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Word Document (*.docx)|*.docx",
            FileName = $"{defaultFileName}.docx"
        };
        if (dialog.ShowDialog() != true) return;

        using var doc = WordprocessingDocument.Create(dialog.FileName, WordprocessingDocumentType.Document);
        var mainPart = doc.AddMainDocumentPart();
        mainPart.Document = new Document();
        var body = mainPart.Document.AppendChild(new Body());

        // Title Paragraph
        body.AppendChild(CreateParagraph($"StockFlow — {title}", "30", true, "0F172A"));
        body.AppendChild(CreateParagraph($"Generated on {DateTime.Now:yyyy-MM-dd HH:mm}  |  Total Rows: {rows.Count}", "18", false, "64748B"));
        body.AppendChild(new Paragraph());

        // Styled Table
        var table = new Table();
        var tblProps = new TableProperties(
            new TableWidth { Width = "5000", Type = TableWidthUnitValues.Pct },
            new TableBorders(
                new TopBorder { Val = BorderValues.Single, Size = 6, Color = "CBD5E1" },
                new BottomBorder { Val = BorderValues.Single, Size = 6, Color = "CBD5E1" },
                new LeftBorder { Val = BorderValues.Single, Size = 4, Color = "E2E8F0" },
                new RightBorder { Val = BorderValues.Single, Size = 4, Color = "E2E8F0" },
                new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4, Color = "E2E8F0" },
                new InsideVerticalBorder { Val = BorderValues.Single, Size = 4, Color = "E2E8F0" }
            )
        );
        table.AppendChild(tblProps);

        // Header Row
        var headerRow = new TableRow();
        foreach (var h in headers)
        {
            var tc = new TableCell(
                new TableCellProperties(
                    new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "4F46E5" },
                    new TableCellMargin(
                        new TopMargin { Width = "80", Type = TableWidthUnitValues.Dxa },
                        new BottomMargin { Width = "80", Type = TableWidthUnitValues.Dxa },
                        new LeftMargin { Width = "100", Type = TableWidthUnitValues.Dxa },
                        new RightMargin { Width = "100", Type = TableWidthUnitValues.Dxa }
                    )
                ),
                CreateParagraph(h, "18", true, "FFFFFF")
            );
            headerRow.AppendChild(tc);
        }
        table.AppendChild(headerRow);

        // Data Rows
        for (var r = 0; r < rows.Count; r++)
        {
            var tr = new TableRow();
            var fill = r % 2 == 1 ? "F8FAFC" : "FFFFFF";
            for (var c = 0; c < headers.Length; c++)
            {
                var val = c < rows[r].Length ? rows[r][c] : string.Empty;
                var tc = new TableCell(
                    new TableCellProperties(
                        new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = fill },
                        new TableCellMargin(
                            new TopMargin { Width = "60", Type = TableWidthUnitValues.Dxa },
                            new BottomMargin { Width = "60", Type = TableWidthUnitValues.Dxa },
                            new LeftMargin { Width = "100", Type = TableWidthUnitValues.Dxa },
                            new RightMargin { Width = "100", Type = TableWidthUnitValues.Dxa }
                        )
                    ),
                    CreateParagraph(val, "17", false, "0F172A")
                );
                tr.AppendChild(tc);
            }
            table.AppendChild(tr);
        }

        body.AppendChild(table);
        mainPart.Document.Save();

        MessageBox.Show($"Exported {rows.Count} rows to Word:\n{dialog.FileName}", "Word Export Complete", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private static Paragraph CreateParagraph(string text, string fontSizeHalfPts, bool bold, string hexColor)
    {
        var runProps = new RunProperties(
            new RunFonts { Ascii = "Segoe UI", HighAnsi = "Segoe UI" },
            new FontSize { Val = fontSizeHalfPts },
            new Color { Val = hexColor }
        );
        if (bold) runProps.AppendChild(new Bold());

        var run = new Run(runProps, new Text(text) { Space = SpaceProcessingModeValues.Preserve });
        return new Paragraph(
            new ParagraphProperties(new SpacingBetweenLines { After = "40" }),
            run);
    }
}
