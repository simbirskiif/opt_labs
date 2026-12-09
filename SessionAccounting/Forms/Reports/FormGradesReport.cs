using System.Drawing;
using SessionAccounting.Common;
using SessionAccounting.Reports;
using SessionAccounting.Repositories;

namespace SessionAccounting.Forms.Reports;

public class FormGradesReport : Form
{
    private readonly GradesPdfReport _report;
    private readonly ComboBox _operation = Ui.CreateComboBox();
    private readonly DateTimePicker _date;

    public FormGradesReport(GradesPdfReport report, ISessionRepository sessionRepository)
    {
        _report = report ?? throw new ArgumentNullException(nameof(report));
        ArgumentNullException.ThrowIfNull(sessionRepository);

        var latestSession = sessionRepository
            .ReadSessions()
            .OrderByDescending(item => item.SessionDate)
            .FirstOrDefault();

        Text = "Отчет: диаграмма оценок в PDF";
        ClientSize = new Size(480, 280);
        MinimumSize = new Size(480, 280);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        _date = new DateTimePicker
        {
            Format = DateTimePickerFormat.Short,
            Value = latestSession?.SessionDate ?? DateTime.Today,
            Dock = DockStyle.Fill
        };

        _operation.Items.Add("Сессии");
        _operation.SelectedIndex = 0;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 4,
            Padding = new Padding(16)
        };

        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        AddRow(layout, 0, "Операция:", _operation);

        AddRow(layout, 1, "Дата сессии:", _date);

        var hint = new Label
        {
            Text = "На диаграмме будет распределение оценок за выбранную дату.",
            AutoSize = true,
            ForeColor = Color.FromArgb(90, 100, 115),
            Margin = new Padding(3, 14, 3, 3)
        };

        layout.Controls.Add(hint, 0, 2);
        layout.SetColumnSpan(hint, 2);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true
        };

        var cancelButton = Ui.CreateButton("Отмена", (_, _) => Close());
        cancelButton.DialogResult = DialogResult.Cancel;
        var generateButton = Ui.CreateButton("Сформировать", Generate_Click);

        buttons.Controls.Add(cancelButton);
        buttons.Controls.Add(generateButton);
        layout.Controls.Add(buttons, 0, 3);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);
        AcceptButton = generateButton;
        CancelButton = cancelButton;
    }

    private static void AddRow(TableLayoutPanel layout, int row, string label, Control control)
    {
        layout.Controls.Add(new Label
        {
            Text = label,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(3, 8, 12, 3)
        }, 0, row);

        control.Dock = DockStyle.Fill;
        control.Margin = new Padding(3, 4, 3, 4);
        layout.Controls.Add(control, 1, row);
    }

    private void Generate_Click(object? sender, EventArgs e)
    {
        var date = _date.Value.Date;

        using var dialog = new SaveFileDialog
        {
            Filter = "Документ PDF (*.pdf)|*.pdf",
            DefaultExt = "pdf",
            FileName = $"Оценки_{date:yyyyMMdd}.pdf",
            RestoreDirectory = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _report.Build(date, dialog.FileName);
            MessageBox.Show($"Отчет сохранен:\n{dialog.FileName}", "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "Ошибка формирования отчета", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
