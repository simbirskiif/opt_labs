using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using W = DocumentFormat.OpenXml.Wordprocessing;

namespace SessionAccounting.Reports.Builders;

public sealed class WordBuilder : IDisposable
{
    private readonly WordprocessingDocument _document;
    private readonly W.Body _body;
    private bool _disposed;

    public WordBuilder(string path)
    {
        _document = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
        var mainPart = _document.AddMainDocumentPart();
        mainPart.Document = new W.Document(new W.Body());
        _body = mainPart.Document.Body!;
    }

    public WordBuilder AddTitle(string text)
    {
        var lines = text.Split('\n');
        _body.Append(CreateParagraph(lines.First(), 18, true));

        foreach (var line in lines.Skip(1))
        {
            _body.Append(CreateParagraph(line, 18, true));
        }

        return this;
    }

    public WordBuilder AddText(string text)
    {
        foreach (var line in text.Split('\n').Select((value, index) => new { value, index }))
        {
            _body.Append(CreateParagraph(line.value, 11, false));
        }

        return this;
    }

    public WordBuilder AddTable(
        IReadOnlyList<string> headers,
        IEnumerable<string[]> rows,
        IReadOnlyList<int> widths)
    {
        if (headers.Count != widths.Count)
        {
            throw new InvalidOperationException("Количество заголовков и ширин колонок не совпадает");
        }

        var data = rows.ToList();
        var table = new W.Table();

        table.AppendChild(new W.TableProperties(
            new W.TableBorders(
                new W.TopBorder { Val = W.BorderValues.Single, Size = 4, Color = "808080" },
                new W.BottomBorder { Val = W.BorderValues.Single, Size = 4, Color = "808080" },
                new W.LeftBorder { Val = W.BorderValues.Single, Size = 4, Color = "808080" },
                new W.RightBorder { Val = W.BorderValues.Single, Size = 4, Color = "808080" },
                new W.InsideHorizontalBorder { Val = W.BorderValues.Single, Size = 4, Color = "808080" },
                new W.InsideVerticalBorder { Val = W.BorderValues.Single, Size = 4, Color = "808080" }),
            new W.TableWidth { Width = "5000", Type = W.TableWidthUnitValues.Pct },
            new W.TableLayout { Type = W.TableLayoutValues.Fixed }));

        var grid = new W.TableGrid();
        foreach (var width in widths)
        {
            grid.Append(new W.GridColumn { Width = width.ToString() });
        }

        table.Append(grid);

        var headerRow = new W.TableRow();
        foreach (var header in headers.Select((text, index) => new { text, index }))
        {
            headerRow.Append(CreateCell(header.text, true, widths[header.index], true));
        }

        table.Append(headerRow);

        foreach (var row in data.Select((values, index) => new { values, index }))
        {
            var tableRow = new W.TableRow();
            foreach (var cell in row.values.Select((text, index) => new { text, index }))
            {
                tableRow.Append(CreateCell(cell.text, false, widths[cell.index], false));
            }

            table.Append(tableRow);
        }

        _body.Append(table);
        _body.Append(CreateParagraph(string.Empty, 8, false));

        return this;
    }

    public WordBuilder AddPageBreak()
    {
        var paragraph = new W.Paragraph(
            new W.Run(new W.Break { Type = W.BreakValues.Page }));
        _body.Append(paragraph);
        return this;
    }

    public void Save()
    {
        if (_disposed)
        {
            return;
        }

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

    private static W.Paragraph CreateParagraph(string text, int fontSize, bool bold)
    {
        var runProperties = new W.RunProperties(
            new W.FontSize { Val = (fontSize * 2).ToString() });

        if (bold)
        {
            runProperties.Append(new W.Bold());
        }

        var run = new W.Run(runProperties, new W.Text(text) { Space = SpaceProcessingModeValues.Preserve });
        var paragraph = new W.Paragraph(run);
        paragraph.ParagraphProperties = new W.ParagraphProperties(
            new W.SpacingBetweenLines { After = "120" });

        return paragraph;
    }

    private static W.TableCell CreateCell(string text, bool bold, int width, bool shaded)
    {
        var cellProperties = new W.TableCellProperties(
            new W.TableCellWidth { Width = width.ToString(), Type = W.TableWidthUnitValues.Dxa });

        if (bold)
        {
            cellProperties.Append(new W.Shading { Fill = "D9E2F3", Val = W.ShadingPatternValues.Clear });
        }

        if (shaded)
        {
            cellProperties.Append(new W.TableCellMargin(
                new W.TopMargin { Width = "60", Type = W.TableWidthUnitValues.Dxa },
                new W.BottomMargin { Width = "60", Type = W.TableWidthUnitValues.Dxa }));
        }

        var runProperties = new W.RunProperties();
        if (bold)
        {
            runProperties.Append(new W.Bold());
        }

        var paragraph = new W.Paragraph(
            new W.Run(runProperties, new W.Text(text) { Space = SpaceProcessingModeValues.Preserve }));

        return new W.TableCell(cellProperties, paragraph);
    }
}
