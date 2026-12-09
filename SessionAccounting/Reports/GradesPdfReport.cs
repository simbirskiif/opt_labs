using Serilog;
using SessionAccounting.Reports.Builders;
using SessionAccounting.Repositories;

namespace SessionAccounting.Reports;

public sealed class GradesPdfReport
{
    private readonly ISessionRepository _sessionRepository;
    private readonly ILogger _logger;

    public GradesPdfReport(
        ISessionRepository sessionRepository,
        ILogger logger)
    {
        _sessionRepository = sessionRepository ?? throw new ArgumentNullException(nameof(sessionRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public void Build(DateTime date, string path)
    {
        try
        {
            _logger.Information(
                "Формирование PDF-отчёта с диаграммой. Дата: {Date:dd.MM.yyyy}. Файл: {Path}",
                date,
                path);

            var sessions = _sessionRepository.ReadSessions(date, date).ToList();
            var grades = sessions
                .SelectMany(item => item.SessionDisciplines)
                .GroupBy(item => item.Grade)
                .OrderBy(group => group.Key)
                .Select(group => new { Grade = group.Key, Count = group.Count() })
                .ToList();

            var labels = grades.Select(item => $"Оценка {item.Grade}").ToList();
            var values = grades.Select(item => (double)item.Count).ToList();
            var total = grades.Sum(item => item.Count);

            var builder = new PdfBuilder();
            builder.AddTitle("Распределение оценок");
            builder.AddText($"Дата сессии: {date:dd.MM.yyyy}");
            builder.AddText($"Всего оценок: {total}");

            if (values.Count == 0)
            {
                builder.AddText("За выбранную дату данные отсутствуют.");
            }
            else
            {
                builder.AddPieChart("Оценки по сессиям", labels, values);
                builder.AddText(
                    "Распределение: " +
                    string.Join("; ", grades.Select(item => $"оценка {item.Grade} — {item.Count}")));
            }

            builder.Save(path);
            _logger.Information("PDF-отчёт сформирован: {Path}. Категорий: {Count}", path, grades.Count);
        }
        catch (Exception exception)
        {
            _logger.Error(exception, "Ошибка формирования PDF-отчёта");
            throw;
        }
    }
}
