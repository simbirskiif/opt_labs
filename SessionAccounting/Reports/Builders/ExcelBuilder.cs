using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using S = DocumentFormat.OpenXml.Spreadsheet;

namespace SessionAccounting.Reports.Builders;

public sealed class ExcelBuilder : IDisposable
{
    private const uint TitleStyle = 1;
    private const uint HeaderStyle = 2;
    private const uint DataStyle = 3;
    private const uint TotalStyle = 4;

    private readonly SpreadsheetDocument _document;
    private readonly WorkbookPart _workbookPart;
    private readonly WorksheetPart _worksheetPart;
    private readonly S.SheetData _sheetData;
    private uint _currentRow = 1;
    private bool _disposed;

    public ExcelBuilder(string path)
    {
        _document = SpreadsheetDocument.Create(path, SpreadsheetDocumentType.Workbook);
        _workbookPart = _document.AddWorkbookPart();
        _workbookPart.Workbook = new S.Workbook();

        _worksheetPart = _workbookPart.AddNewPart<WorksheetPart>();
        _sheetData = new S.SheetData();
        _worksheetPart.Worksheet = new S.Worksheet(_sheetData);

        var sheets = _workbookPart.Workbook.AppendChild(new S.Sheets());
        sheets.Append(new S.Sheet
        {
            Id = _workbookPart.GetIdOfPart(_worksheetPart),
            SheetId = 1,
            Name = "Отчет"
        });

        var stylesPart = _workbookPart.AddNewPart<WorkbookStylesPart>();
        stylesPart.Stylesheet = CreateStylesheet();
        stylesPart.Stylesheet.Save();

        var columns = new S.Columns(
            new S.Column { Min = 1, Max = 1, Width = 32, CustomWidth = true },
            new S.Column { Min = 2, Max = 2, Width = 18, CustomWidth = true },
            new S.Column { Min = 3, Max = 3, Width = 16, CustomWidth = true },
            new S.Column { Min = 4, Max = 4, Width = 16, CustomWidth = true },
            new S.Column { Min = 5, Max = 5, Width = 20, CustomWidth = true },
            new S.Column { Min = 6, Max = 6, Width = 20, CustomWidth = true });

        _worksheetPart.Worksheet.InsertAt(columns, 0);
    }

    public ExcelBuilder AddTitle(string text)
    {
        AppendRow(new[] { text }, TitleStyle);
        return this;
    }

    public ExcelBuilder AddText(string text)
    {
        AppendRow(new[] { text }, 0);
        return this;
    }

    public ExcelBuilder AddTable(IReadOnlyList<string> headers, IEnumerable<string[]> rows)
    {
        var data = rows.ToList();

        if (data.Any(row => row.Length != headers.Count))
        {
            throw new InvalidOperationException("Количество значений в строке не совпадает с количеством колонок");
        }

        AppendRow(headers.ToArray(), HeaderStyle);

        foreach (var row in data.Select((values, index) => new { values, index }))
        {
            AppendRow(row.values, DataStyle);
        }

        return this;
    }

    public ExcelBuilder AddTotalRow(IEnumerable<string> values)
    {
        AppendRow(values.ToArray(), TotalStyle);
        return this;
    }

    public void Save()
    {
        if (_disposed)
        {
            return;
        }

        _worksheetPart.Worksheet.Save();
        _workbookPart.Workbook.Save();
        _document.Dispose();
        _disposed = true;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _document.Dispose();
        _disposed = true;
    }

    private void AppendRow(IReadOnlyList<string> values, uint styleIndex)
    {
        var row = new S.Row { RowIndex = _currentRow };

        for (var index = 0; index < values.Count; index++)
        {
            row.Append(CreateCell(index + 1, values[index], styleIndex));
        }

        _sheetData.Append(row);
        _currentRow++;
    }

    private S.Cell CreateCell(int column, string value, uint styleIndex)
    {
        return new S.Cell
        {
            CellReference = GetCellReference(column, _currentRow),
            StyleIndex = styleIndex,
            DataType = S.CellValues.InlineString,
            InlineString = new S.InlineString(
                new S.Text(value) { Space = SpaceProcessingModeValues.Preserve })
        };
    }

    private static string GetCellReference(int column, uint row)
    {
        var dividend = column;
        var columnName = string.Empty;

        while (dividend > 0)
        {
            var modulo = (dividend - 1) % 26;
            columnName = Convert.ToChar('A' + modulo) + columnName;
            dividend = (dividend - modulo) / 26;
        }

        return $"{columnName}{row}";
    }

    private static S.Stylesheet CreateStylesheet()
    {
        var fonts = new S.Fonts(
            new S.Font(new S.FontSize { Val = 11 }, new S.FontName { Val = "Calibri" }),
            new S.Font(new S.Bold(), new S.FontSize { Val = 14 }, new S.FontName { Val = "Calibri" }),
            new S.Font(new S.Bold(), new S.FontSize { Val = 11 }, new S.FontName { Val = "Calibri" }),
            new S.Font(new S.Bold(), new S.FontSize { Val = 11 }, new S.FontName { Val = "Calibri" }))
        {
            Count = 4
        };

        var fills = new S.Fills(
            new S.Fill(new S.PatternFill { PatternType = S.PatternValues.None }),
            new S.Fill(new S.PatternFill { PatternType = S.PatternValues.Gray125 }),
            new S.Fill(new S.PatternFill(
                new S.ForegroundColor { Rgb = "D9E2F3" })
            {
                PatternType = S.PatternValues.Solid
            }))
        {
            Count = 3
        };

        var borders = new S.Borders(
            new S.Border(),
            new S.Border(
                new S.LeftBorder { Style = S.BorderStyleValues.Thin, Color = new S.Color { Rgb = "808080" } },
                new S.RightBorder { Style = S.BorderStyleValues.Thin, Color = new S.Color { Rgb = "808080" } },
                new S.TopBorder { Style = S.BorderStyleValues.Thin, Color = new S.Color { Rgb = "808080" } },
                new S.BottomBorder { Style = S.BorderStyleValues.Thin, Color = new S.Color { Rgb = "808080" } }))
        {
            Count = 2
        };

        var cellFormats = new S.CellFormats(
            new S.CellFormat { FontId = 0, FillId = 0, BorderId = 0 },
            new S.CellFormat { FontId = 1, FillId = 0, BorderId = 0, ApplyFont = true },
            new S.CellFormat
            {
                FontId = 2,
                FillId = 2,
                BorderId = 1,
                ApplyFont = true,
                ApplyFill = true,
                ApplyBorder = true,
                Alignment = new S.Alignment
                {
                    Horizontal = S.HorizontalAlignmentValues.Center,
                    Vertical = S.VerticalAlignmentValues.Center,
                    WrapText = true
                }
            },
            new S.CellFormat
            {
                FontId = 0,
                FillId = 0,
                BorderId = 1,
                ApplyBorder = true,
                Alignment = new S.Alignment
                {
                    Vertical = S.VerticalAlignmentValues.Top,
                    WrapText = true
                }
            },
            new S.CellFormat
            {
                FontId = 3,
                FillId = 0,
                BorderId = 1,
                ApplyFont = true,
                ApplyBorder = true
            })
        {
            Count = 5
        };

        return new S.Stylesheet(fonts, fills, borders, cellFormats);
    }
}
