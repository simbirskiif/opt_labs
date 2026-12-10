using Serilog;
using SessionAccounting.Entities;
using SessionAccounting.Reports.Builders;
using SessionAccounting.Repositories;

namespace SessionAccounting.Reports;

public sealed class OperationsExcelReport
{
    private readonly IStudentRepository _studentRepository;
    private readonly IStudentGroupRepository _groupRepository;
    private readonly ISessionRepository _sessionRepository;
    private readonly IScholarshipPaymentRepository _paymentRepository;
    private readonly ILogger _logger;

    public OperationsExcelReport(
        IStudentRepository studentRepository,
        IStudentGroupRepository groupRepository,
        ISessionRepository sessionRepository,
        IScholarshipPaymentRepository paymentRepository,
        ILogger logger)
    {
        _studentRepository = studentRepository ?? throw new ArgumentNullException(nameof(studentRepository));
        _groupRepository = groupRepository ?? throw new ArgumentNullException(nameof(groupRepository));
        _sessionRepository = sessionRepository ?? throw new ArgumentNullException(nameof(sessionRepository));
        _paymentRepository = paymentRepository ?? throw new ArgumentNullException(nameof(paymentRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public void Build(int studentId, DateTime dateFrom, DateTime dateTo, string path)
    {
        try
        {
            _logger.Information(
                "Формирование Excel-отчёта по операциям. Студент: {StudentId}. Период: {DateFrom:dd.MM.yyyy} - {DateTo:dd.MM.yyyy}. Файл: {Path}",
                studentId,
                dateFrom,
                dateTo,
                path);

            var student = _studentRepository.ReadStudentById(studentId)
                ?? throw new InvalidOperationException("Студент не найден");
            var group = _groupRepository.ReadStudentGroupById(student.GroupId)?.Number ?? string.Empty;
            var sessions = _sessionRepository.ReadSessions(dateFrom, dateTo, studentId).ToList();
            var payments = _paymentRepository.ReadScholarshipPayments(dateFrom, dateTo, studentId).ToList();

            var operations = new List<(DateTime Date, string[] Values)>();

            foreach (var session in sessions)
            {
                var grades = session.SessionDisciplines
                    .OrderByDescending(item => item.Grade)
                    .Select(item => item.Grade.ToString())
                    .ToList();

                operations.Add((session.SessionDate, new[]
                {
                    session.SessionDate.ToString("dd.MM.yyyy"),
                    "Сессия",
                    session.SessionDisciplines.Count.ToString(),
                    session.AverageGrade.ToString("0.00"),
                    string.Join(", ", grades),
                    string.Empty
                }));
            }

            foreach (var payment in payments)
            {
                operations.Add((payment.PaymentDate, new[]
                {
                    payment.PaymentDate.ToString("dd.MM.yyyy"),
                    "Выплата стипендии",
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    payment.Amount.ToString("0.00")
                }));
            }

            var rows = operations
                .OrderByDescending(item => item.Date)
                .Select(item => item.Values)
                .ToList();

            var totalDisciplines = sessions.Sum(item => item.SessionDisciplines.Count);
            var overallAverage = GetAverageGrade(sessions);
            var totalPayments = payments.Sum(item => item.Amount);

            using var builder = new ExcelBuilder(path);
            builder.AddTitle("Отчёт по операциям студента");
            builder.AddText($"Период: {dateFrom:dd.MM.yyyy} - {dateTo:dd.MM.yyyy}");
            builder.AddText($"Студент: {student.FullName}, группа: {group}");
            builder.AddTable(
                ["Дата", "Операция", "Дисциплин", "Средний балл", "Оценки", "Сумма выплаты, руб."],
                rows);
            builder.AddTotalRow([
                "Итого",
                $"Сессий: {sessions.Count}, выплат: {payments.Count}",
                totalDisciplines.ToString(),
                overallAverage.ToString("0.00"),
                string.Empty,
                totalPayments.ToString("0.00")
            ]);

            builder.Save();
            _logger.Information(
                "Excel-отчёт сформирован: {Path}. Студент: {StudentId}, операций: {Count}",
                path,
                studentId,
                rows.Count);
        }
        catch (Exception exception)
        {
            _logger.Error(exception, "Ошибка формирования Excel-отчёта");
            throw;
        }
    }

    private static decimal GetAverageGrade(IReadOnlyCollection<Session> sessions)
    {
        var grades = sessions
            .SelectMany(item => item.SessionDisciplines)
            .Select(item => (decimal)item.Grade)
            .ToList();

        return grades.Count == 0 ? 0m : Math.Round(grades.Average(), 2);
    }
}
