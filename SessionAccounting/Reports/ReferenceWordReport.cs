using Serilog;
using SessionAccounting.Common;
using SessionAccounting.Entities;
using SessionAccounting.Entities.Enums;
using SessionAccounting.Reports.Builders;
using SessionAccounting.Repositories;

namespace SessionAccounting.Reports;

public sealed class ReferenceWordReport
{
    private readonly IFacultyRepository _facultyRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IStudentGroupRepository _groupRepository;
    private readonly ITeacherRepository _teacherRepository;
    private readonly IDisciplineRepository _disciplineRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly ILogger _logger;

    public ReferenceWordReport(
        IFacultyRepository facultyRepository,
        IDepartmentRepository departmentRepository,
        IStudentGroupRepository groupRepository,
        ITeacherRepository teacherRepository,
        IDisciplineRepository disciplineRepository,
        IStudentRepository studentRepository,
        ILogger logger)
    {
        _facultyRepository = facultyRepository ?? throw new ArgumentNullException(nameof(facultyRepository));
        _departmentRepository = departmentRepository ?? throw new ArgumentNullException(nameof(departmentRepository));
        _groupRepository = groupRepository ?? throw new ArgumentNullException(nameof(groupRepository));
        _teacherRepository = teacherRepository ?? throw new ArgumentNullException(nameof(teacherRepository));
        _disciplineRepository = disciplineRepository ?? throw new ArgumentNullException(nameof(disciplineRepository));
        _studentRepository = studentRepository ?? throw new ArgumentNullException(nameof(studentRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public void Build(IReadOnlyCollection<string> selectedEntities, string path)
    {
        try
        {
            _logger.Information(
                "Формирование Word-отчёта по справочникам. Сущности: {Entities}. Файл: {Path}",
                string.Join(", ", selectedEntities),
                path);

            using var builder = new WordBuilder(path);
            builder.AddTitle("Справочники");
            builder.AddText($"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}\nВыбрано сущностей: {selectedEntities.Count}");

            if (selectedEntities.Contains(nameof(Faculty)))
            {
                AddFaculties(builder);
            }

            if (selectedEntities.Contains(nameof(Department)))
            {
                AddDepartments(builder);
            }

            if (selectedEntities.Contains(nameof(StudentGroup)))
            {
                AddGroups(builder);
            }

            if (selectedEntities.Contains(nameof(Teacher)))
            {
                AddTeachers(builder);
            }

            if (selectedEntities.Contains(nameof(Discipline)))
            {
                AddDisciplines(builder);
            }

            if (selectedEntities.Contains(nameof(Student)))
            {
                if (selectedEntities.Count > 1)
                {
                    builder.AddPageBreak();
                }

                AddStudents(builder);
            }

            builder.Save();
            _logger.Information("Word-отчёт сформирован: {Path}", path);
        }
        catch (Exception exception)
        {
            _logger.Error(exception, "Ошибка формирования Word-отчёта");
            throw;
        }
    }

    private void AddFaculties(WordBuilder builder)
    {
        var faculties = _facultyRepository.ReadFaculties().ToList();
        builder.AddTitle("Факультеты");
        builder.AddTable(
            ["Id", "Название", "Сокращение"],
            faculties.Select(item => new[] { item.Id.ToString(), item.Name, item.ShortName }),
            [800, 4500, 2000]);
    }

    private void AddDepartments(WordBuilder builder)
    {
        var faculties = _facultyRepository.ReadFaculties().ToDictionary(item => item.Id, item => item.Name);
        var departments = _departmentRepository.ReadDepartments().ToList();

        builder.AddTitle("Кафедры");
        builder.AddTable(
            ["Id", "Название", "Факультет"],
            departments.Select(item => new[]
            {
                item.Id.ToString(),
                item.Name,
                faculties.GetValueOrDefault(item.FacultyId, string.Empty)
            }),
            [800, 3500, 3000]);
    }

    private void AddGroups(WordBuilder builder)
    {
        var departments = _departmentRepository.ReadDepartments().ToDictionary(item => item.Id, item => item.Name);
        var groups = _groupRepository.ReadStudentGroups().ToList();

        builder.AddTitle("Группы");
        builder.AddTable(
            ["Id", "Номер", "Кафедра", "Курс"],
            groups.Select(item => new[]
            {
                item.Id.ToString(),
                item.Number,
                departments.GetValueOrDefault(item.DepartmentId, string.Empty),
                item.Course.ToString()
            }),
            [800, 2200, 3500, 1000]);
    }

    private void AddTeachers(WordBuilder builder)
    {
        var departments = _departmentRepository.ReadDepartments().ToDictionary(item => item.Id, item => item.Name);
        var teachers = _teacherRepository.ReadTeachers().ToList();

        builder.AddTitle("Преподаватели");
        builder.AddTable(
            ["Id", "ФИО", "Должность", "Кафедра"],
            teachers.Select(item => new[]
            {
                item.Id.ToString(),
                item.FullName,
                item.Position.GetDescription(),
                departments.GetValueOrDefault(item.DepartmentId, string.Empty)
            }),
            [800, 3200, 2600, 3000]);
    }

    private void AddDisciplines(WordBuilder builder)
    {
        var departments = _departmentRepository.ReadDepartments().ToDictionary(item => item.Id, item => item.Name);
        var disciplines = _disciplineRepository.ReadDisciplines().ToList();

        builder.AddTitle("Дисциплины");
        builder.AddTable(
            ["Id", "Название", "Кафедра", "Семестр"],
            disciplines.Select(item => new[]
            {
                item.Id.ToString(),
                item.Name,
                departments.GetValueOrDefault(item.DepartmentId, string.Empty),
                item.Semester.ToString()
            }),
            [800, 3500, 3200, 1000]);
    }

    private void AddStudents(WordBuilder builder)
    {
        var groups = _groupRepository.ReadStudentGroups().ToDictionary(item => item.Id, item => item.Number);
        var students = _studentRepository.ReadStudents().ToList();

        builder.AddTitle("Студенты");
        builder.AddTable(
            ["Id", "ФИО", "Группа", "Статус", "Средний балл", "Стипендия", "Общежитие"],
            students.Select(item => new[]
            {
                item.Id.ToString(),
                item.FullName,
                groups.GetValueOrDefault(item.GroupId, string.Empty),
                GetSocialStatusDescription(item.SocialStatus),
                item.AverageGrade.ToString("0.00"),
                item.ScholarshipAmount.ToString("0.00"),
                item.DormitoryPayment.ToString("0.00")
            }),
            [600, 1900, 1200, 1700, 1200, 1350, 1500]);
    }

    private static string GetSocialStatusDescription(StudentSocialStatus status)
    {
        var descriptions = Enum.GetValues<StudentSocialStatus>()
            .Where(value => value != StudentSocialStatus.None && status.HasFlag(value))
            .Select(value => value.GetDescription())
            .ToList();

        return descriptions.Count == 0 ? "Нет" : string.Join(", ", descriptions);
    }
}
