using System.Drawing;
using SessionAccounting.Common;
using SessionAccounting.Entities;
using SessionAccounting.Reports;

namespace SessionAccounting.Forms.Reports;

public class FormReferenceReport : Form
{
    private readonly ReferenceWordReport _report;
    private readonly Dictionary<string, CheckBox> _checkBoxes = new();

    public FormReferenceReport(ReferenceWordReport report)
    {
        _report = report ?? throw new ArgumentNullException(nameof(report));

        Text = "Отчет: справочники в Word";
        ClientSize = new Size(480, 430);
        MinimumSize = new Size(480, 430);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(16)
        };

        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        layout.Controls.Add(new Label
        {
            Text = "Выберите справочники для выгрузки:",
            AutoSize = true,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            Margin = new Padding(3, 3, 3, 10)
        }, 0, 0);

        var group = new GroupBox
        {
            Text = "Справочники",
            Dock = DockStyle.Fill
        };

        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(10)
        };

        AddCheckBox(panel, nameof(Faculty), "Факультеты");
        AddCheckBox(panel, nameof(Department), "Кафедры");
        AddCheckBox(panel, nameof(StudentGroup), "Группы");
        AddCheckBox(panel, nameof(Teacher), "Преподаватели");
        AddCheckBox(panel, nameof(Discipline), "Дисциплины");
        AddCheckBox(panel, nameof(Student), "Студенты");

        group.Controls.Add(panel);
        layout.Controls.Add(group, 0, 1);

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
        layout.Controls.Add(buttons, 0, 2);

        Controls.Add(layout);
        AcceptButton = generateButton;
        CancelButton = cancelButton;
    }

    private void AddCheckBox(FlowLayoutPanel panel, string key, string text)
    {
        var checkBox = new CheckBox
        {
            Text = text,
            AutoSize = true,
            Checked = true,
            Margin = new Padding(0, 4, 0, 4)
        };

        _checkBoxes[key] = checkBox;
        panel.Controls.Add(checkBox);
    }

    private void Generate_Click(object? sender, EventArgs e)
    {
        var selected = _checkBoxes
            .Where(item => item.Value.Checked)
            .Select(item => item.Key)
            .ToList();

        if (selected.Count == 0)
        {
            MessageBox.Show("Выберите хотя бы один справочник", "Проверка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "Документ Word (*.docx)|*.docx",
            DefaultExt = "docx",
            FileName = $"Справочники_{DateTime.Now:yyyyMMdd_HHmm}.docx",
            RestoreDirectory = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _report.Build(selected, dialog.FileName);
            MessageBox.Show($"Отчет сохранен:\n{dialog.FileName}", "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "Ошибка формирования отчета", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
