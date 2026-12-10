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

            var lastPayment = payments
                .OrderByDescending(item => item.PaymentDate)
                .Select(item => item.PaymentDate.ToString("dd.MM.yyyy"))
                .FirstOrDefault() ?? string.Empty;

            var rows = new List<string[]>
            {
                new[]
                {
                    student.FullName,
                    group,
                    sessions.Count.ToString(),
                    GetAverageGrade(sessions).ToString("0.00"),
                    payments.Sum(payment => payment.Amount).ToString("0.00"),
                    lastPayment
                }
            };

            var totalSessions = rows.Sum(row => int.Parse(row[2]));
            var totalPayments = rows.Sum(row => decimal.Parse(row[4]));
            var overallAverage = GetAverageGrade(sessions);

            using var builder = new ExcelBuilder(path);
            builder.AddTitle("Отчёт по операциям");
            builder.AddText($"Период: {dateFrom:dd.MM.yyyy} - {dateTo:dd.MM.yyyy}");
            builder.AddText($"Студент: {student.FullName}");
            builder.AddTable(
                ["Студент", "Группа", "Кол-во сессий", "Средний балл", "Сумма выплат, руб.", "Последняя выплата"],
                rows);
            builder.AddTotalRow([
                "Итого",
                string.Empty,
                totalSessions.ToString(),
                overallAverage.ToString("0.00"),
                totalPayments.ToString("0.00"),
                string.Empty
            ]);

            builder.Save();
            _logger.Information("Excel-отчёт сформирован: {Path}. Студент: {StudentId}", path, studentId);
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
