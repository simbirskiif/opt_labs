using System.Drawing;
using SessionAccounting.Common;
using SessionAccounting.Reports;

namespace SessionAccounting.Forms.Reports;

public class FormOperationsReport : Form
{
    private readonly OperationsExcelReport _report;
    private readonly ComboBox _reference = Ui.CreateComboBox();
    private readonly DateTimePicker _dateFrom;
    private readonly DateTimePicker _dateTo;

    public FormOperationsReport(OperationsExcelReport report)
    {
        _report = report ?? throw new ArgumentNullException(nameof(report));

        Text = "Отчет: операции в Excel";
        ClientSize = new Size(500, 330);
        MinimumSize = new Size(500, 330);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        _dateFrom = new DateTimePicker
        {
            Format = DateTimePickerFormat.Short,
            Value = DateTime.Today.AddYears(-1),
            Dock = DockStyle.Fill
        };

        _dateTo = new DateTimePicker
        {
            Format = DateTimePickerFormat.Short,
            Value = DateTime.Today,
            Dock = DockStyle.Fill
        };

        _reference.Items.Add("Студент");
        _reference.SelectedIndex = 0;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 5,
            Padding = new Padding(16)
        };

        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        AddRow(layout, 0, "Сущность-справочник:", _reference);

        AddRow(layout, 1, "Период с:", _dateFrom);
        AddRow(layout, 2, "Период по:", _dateTo);

        var hint = new Label
        {
            Text = "В отчет попадут сессии и выплаты стипендий за выбранный период.",
            AutoSize = true,
            ForeColor = Color.FromArgb(90, 100, 115),
            Margin = new Padding(3, 14, 3, 3)
        };

        layout.Controls.Add(hint, 0, 3);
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
        layout.Controls.Add(buttons, 0, 4);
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
        var dateFrom = _dateFrom.Value.Date;
        var dateTo = _dateTo.Value.Date;

        if (dateFrom > dateTo)
        {
            MessageBox.Show("Дата начала периода не может быть больше даты окончания", "Проверка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "Документ Excel (*.xlsx)|*.xlsx",
            DefaultExt = "xlsx",
            FileName = $"Операции_{dateFrom:yyyyMMdd}_{dateTo:yyyyMMdd}.xlsx",
            RestoreDirectory = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _report.Build(dateFrom, dateTo, dialog.FileName);
            MessageBox.Show($"Отчет сохранен:\n{dialog.FileName}", "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "Ошибка формирования отчета", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
