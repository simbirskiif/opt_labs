using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Shapes.Charts;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace SessionAccounting.Reports.Builders;

public sealed class PdfBuilder
{
    private readonly Document _document;
    private readonly Section _section;

    static PdfBuilder()
    {
        GlobalFontSettings.UseWindowsFontsUnderWindows = true;
    }

    public PdfBuilder()
    {
        _document = new Document();
        _document.Info.Title = "Отчет";
        _document.Info.Author = "SessionAccounting";

        var normalStyle = _document.Styles[StyleNames.Normal]!;
        normalStyle.Font.Name = "Arial";
        normalStyle.Font.Size = 11;

        _section = _document.AddSection();
        _section.PageSetup.PageFormat = PageFormat.A4;
        _section.PageSetup.Orientation = MigraDoc.DocumentObjectModel.Orientation.Portrait;
        _section.PageSetup.TopMargin = Unit.FromCentimeter(2);
        _section.PageSetup.BottomMargin = Unit.FromCentimeter(2);
        _section.PageSetup.LeftMargin = Unit.FromCentimeter(2);
        _section.PageSetup.RightMargin = Unit.FromCentimeter(2);
    }

    public PdfBuilder AddTitle(string text)
    {
        var paragraph = _section.AddParagraph(text);
        paragraph.Format.Font.Bold = true;
        paragraph.Format.Font.Size = 18;
        paragraph.Format.SpaceAfter = Unit.FromCentimeter(0.4);
        return this;
    }

    public PdfBuilder AddText(string text)
    {
        foreach (var line in text.Split('\n').Select((value, index) => new { value, index }))
        {
            var paragraph = _section.AddParagraph(line.value);
            paragraph.Format.SpaceAfter = Unit.FromCentimeter(0.2);
        }

        return this;
    }

    public PdfBuilder AddPieChart(
        string title,
        IReadOnlyList<string> labels,
        IReadOnlyList<double> values)
    {
        if (labels.Count != values.Count)
        {
            throw new InvalidOperationException("Количество подписей и значений диаграммы не совпадает");
        }

        var titleParagraph = _section.AddParagraph(title);
        titleParagraph.Format.Font.Bold = true;
        titleParagraph.Format.Font.Size = 13;
        titleParagraph.Format.SpaceAfter = Unit.FromCentimeter(0.3);

        var chart = _section.AddChart(ChartType.Pie2D);
        chart.Width = Unit.FromCentimeter(16);
        chart.Height = Unit.FromCentimeter(10);

        var series = chart.SeriesCollection.AddSeries();
        series.Add(values.ToArray());

        var xSeries = chart.XValues.AddXSeries();
        xSeries.Add(labels.ToArray());

        chart.DataLabel.Type = DataLabelType.Value;
        chart.DataLabel.Position = DataLabelPosition.OutsideEnd;

        return this;
    }

    public void Save(string path)
    {
        var renderer = new PdfDocumentRenderer
        {
            Document = _document
        };

        renderer.RenderDocument();
        renderer.Save(path);
    }
}
