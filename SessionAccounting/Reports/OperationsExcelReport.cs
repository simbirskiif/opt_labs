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

    public void Build(DateTime dateFrom, DateTime dateTo, string path)
    {
        try
        {
            _logger.Information(
                "Формирование Excel-отчёта по операциям. Период: {DateFrom:dd.MM.yyyy} - {DateTo:dd.MM.yyyy}. Файл: {Path}",
                dateFrom,
                dateTo,
                path);

            var students = _studentRepository.ReadStudents().ToList();
            var groups = _groupRepository.ReadStudentGroups().ToDictionary(item => item.Id, item => item.Number);
            var sessions = _sessionRepository.ReadSessions(dateFrom, dateTo).ToList();
            var payments = _paymentRepository.ReadScholarshipPayments(dateFrom, dateTo).ToList();

            var sessionsByStudent = sessions
                .GroupBy(item => item.StudentId)
                .ToDictionary(group => group.Key, group => group.ToList());

            var paymentsByStudent = payments
                .GroupBy(item => item.StudentId)
                .ToDictionary(group => group.Key, group => group.ToList());

            var rows = students
                .Select(student => new
                {
                    Student = student,
                    Sessions = sessionsByStudent.GetValueOrDefault(student.Id, []),
                    Payments = paymentsByStudent.GetValueOrDefault(student.Id, [])
                })
                .Where(item => item.Sessions.Count > 0 || item.Payments.Count > 0)
                .Select(item => new[]
                {
                    item.Student.FullName,
                    groups.GetValueOrDefault(item.Student.GroupId, string.Empty),
                    item.Sessions.Count.ToString(),
                    GetAverageGrade(item.Sessions).ToString("0.00"),
                    item.Payments.Sum(payment => payment.Amount).ToString("0.00"),
                    item.Payments.Count == 0
                        ? string.Empty
                        : item.Payments.Max(payment => payment.PaymentDate).ToString("dd.MM.yyyy")
                })
                .ToList();

            var totalSessions = rows.Sum(row => int.Parse(row[2]));
            var totalPayments = rows.Sum(row => decimal.Parse(row[4]));
            var overallAverage = GetAverageGrade(sessions);

            using var builder = new ExcelBuilder(path);
            builder.AddTitle("Отчёт по операциям");
            builder.AddText($"Период: {dateFrom:dd.MM.yyyy} - {dateTo:dd.MM.yyyy}");
            builder.AddText("Сущность-справочник: Студент");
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
            _logger.Information("Excel-отчёт сформирован: {Path}. Строк: {Rows}", path, rows.Count);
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
