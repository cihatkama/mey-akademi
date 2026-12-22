using MeyAkademi.Application.Features.Analytics;
using MeyAkademi.Domain.Enums;
using MeyAkademi.Domain.Scoring;
using MeyAkademi.Persistence.Contexts;
using MeyAkademi.Persistence.Repositories;
using MeyAkademi.Persistence.Seeds;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MeyAkademi.UnitTests.Exams;

public sealed class DemoDataSeederTests : IDisposable
{
    private static readonly DemoDataOptions Options = new() { Enabled = true, Years = 3, TotalStudents = 48, ExamsPerYear = 10 };
    private static readonly DateOnly Today = new(2026, 12, 18);

    private readonly SqliteConnection _connection;
    private readonly ApplicationDbContext _context;

    public DemoDataSeederTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options);
        _context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task Seed_CreatesCohortsAndExams_OnlyOnce()
    {
        var summary = await new DemoDataSeeder(_context, Options).SeedAsync(Today);

        Assert.False(summary.Skipped);
        Assert.Equal(48, await _context.Students.CountAsync());
        Assert.Equal(30, await _context.MockExams.CountAsync());
        Assert.Equal(summary.Results, await _context.ExamResults.CountAsync());

        // Yalnızca içinde bulunulan yılın öğrencileri aktif; öncekiler mezun.
        Assert.Equal(16, await _context.Students.CountAsync(s => s.Status == StudentStatus.Active));
        Assert.All(await _context.Students.Where(s => s.Status == StudentStatus.Active).ToListAsync(),
            s => Assert.StartsWith("2027", s.StudentNumber));

        var again = await new DemoDataSeeder(_context, Options).SeedAsync(Today);
        Assert.True(again.Skipped);
        Assert.Equal(48, await _context.Students.CountAsync());
    }

    [Fact]
    public async Task Seed_ProducesValidResults()
    {
        await new DemoDataSeeder(_context, Options).SeedAsync(Today);
        _context.ChangeTracker.Clear();

        var exams = await _context.MockExams.ToDictionaryAsync(e => e.Id);
        var students = await _context.Students.ToDictionaryAsync(s => s.Id);
        var results = await _context.ExamResults.ToListAsync();

        Assert.NotEmpty(results);
        foreach (var result in results)
        {
            var exam = exams[result.MockExamId];
            var student = students[result.StudentId];

            // Gelecekteki denemelere sonuç yok; öğrenci yalnızca kendi dönemindeki denemelere girer.
            Assert.True(exam.ExamDate <= Today);
            Assert.Equal(student.EnrollmentDate.Year, exam.ExamDate.Month >= 9 ? exam.ExamDate.Year : exam.ExamDate.Year - 1);

            var expected = exam.Type == ExamType.Tyt
                ? YksScoring.SubjectsOf(ExamType.Tyt)
                : YksScoring.ScoredSubjects(ExamType.Ayt, student.Field);
            Assert.Equal(expected.Order(), result.Subjects.Select(s => s.Subject).Order());
            Assert.NotEqual(FieldOfStudy.Dil, exam.Type == ExamType.Ayt ? student.Field : null);

            foreach (var s in result.Subjects)
                Assert.Null(YksScoring.Validate(exam.Type, s.Subject, s.Correct, s.Wrong));
        }

        // Analizler, öğrencinin çözmediği AYT testlerini ortalamaya katmaz.
        var ayt = exams.Values.First(e => e.Type == ExamType.Ayt && e.ExamDate <= Today);
        var analysis = (await new AnalyticsService(new UnitOfWork(_context)).GetExamAnalysisAsync(ayt.Id)).Data!;
        Assert.All(analysis.Subjects, s => Assert.True(s.AverageNet > 0, s.SubjectName));
    }
}
