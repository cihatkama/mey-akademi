using MeyAkademi.Application.DTOs.Exams;
using MeyAkademi.Application.DTOs.Students;
using MeyAkademi.Application.Features.Analytics;
using MeyAkademi.Application.Features.Exams;
using MeyAkademi.Application.Features.Students;
using MeyAkademi.Domain.Enums;
using MeyAkademi.Persistence.Contexts;
using MeyAkademi.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MeyAkademi.UnitTests.Exams;

public sealed class MockExamServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ApplicationDbContext _context;
    private readonly MockExamService _exams;
    private readonly StudentService _students;
    private readonly AnalyticsService _analytics;

    public MockExamServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options);
        _context.Database.EnsureCreated();

        var unitOfWork = new UnitOfWork(_context);
        _exams = new MockExamService(unitOfWork);
        _students = new StudentService(unitOfWork, TimeProvider.System);
        _analytics = new AnalyticsService(unitOfWork);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task SaveResults_ThenUpdate_ReplacesAnswersAndRanks()
    {
        var ali = await CreateStudentAsync("1", "A", FieldOfStudy.Sayisal);
        var ayse = await CreateStudentAsync("2", "A", FieldOfStudy.EsitAgirlik);
        var exam = await CreateExamAsync(ExamType.Tyt);

        var saved = await _exams.SaveResultsAsync(exam, [Tyt(ali, 30, 10), Tyt(ayse, 20, 0)]);
        Assert.True(saved.IsSuccess, saved.Message);

        // Ali'nin sonucunu düzelt: aynı öğrenci için ikinci kayıt oluşmamalı.
        saved = await _exams.SaveResultsAsync(exam, [Tyt(ali, 10, 0)]);
        Assert.True(saved.IsSuccess, saved.Message);
        _context.ChangeTracker.Clear();

        var results = (await _exams.GetResultsAsync(exam)).Data!;
        Assert.Equal(2, results.Count);
        Assert.Equal(1, await _context.ExamResults.CountAsync(r => r.StudentId == ali));

        // Ayşe: 4 × 20 = 80 net → 66.67; Ali: 4 × 10 = 40 net → 33.33
        Assert.Equal(ayse, results[0].StudentId);
        Assert.Equal(1, results[0].Rank);
        Assert.Equal(66.67m, results[0].Score);
        Assert.Equal(40m, results[1].TotalNet);
        Assert.Equal(2, results[1].Rank);
    }

    [Fact]
    public async Task SaveResults_InvalidRow_SavesNothing()
    {
        var ali = await CreateStudentAsync("1", "A", FieldOfStudy.Sayisal);
        var ayse = await CreateStudentAsync("2", "A", FieldOfStudy.Sayisal);
        var exam = await CreateExamAsync(ExamType.Tyt);

        var bad = Tyt(ayse, 15, 0);
        bad.Subjects[1] = new SubjectAnswerRequest { Subject = ExamSubject.TytSosyal, Correct = 15, Wrong = 6 }; // 21 > 20 soru

        var result = await _exams.SaveResultsAsync(exam, [Tyt(ali, 20, 0), bad]);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, e => e.Contains("20 soruyu aşamaz"));
        Assert.Equal(0, await _context.ExamResults.CountAsync());
    }

    [Fact]
    public async Task AytScore_FollowsStudentsCurrentField()
    {
        var ali = await CreateStudentAsync("1", "A", FieldOfStudy.Sayisal);
        var exam = await CreateExamAsync(ExamType.Ayt);
        await _exams.SaveResultsAsync(exam, [new SaveExamResultRequest
        {
            StudentId = ali,
            Subjects =
            [
                new() { Subject = ExamSubject.AytMatematik, Correct = 40 },
                new() { Subject = ExamSubject.AytEdebiyatSosyal1, Correct = 0 }
            ]
        }]);

        Assert.Equal(50m, (await _exams.GetResultsAsync(exam)).Data![0].Score); // SAY: 40 / 80

        var student = (await _students.GetByIdAsync(ali)).Data!;
        await _students.UpdateAsync(ali, new UpdateStudentRequest
        {
            StudentNumber = student.StudentNumber, FirstName = student.FirstName, LastName = student.LastName,
            Email = student.Email, GradeLevel = 12, Section = "A", Field = FieldOfStudy.Dil, Status = StudentStatus.Active
        });
        _context.ChangeTracker.Clear();

        Assert.Null((await _exams.GetResultsAsync(exam)).Data![0].Score);
    }

    [Fact]
    public async Task ExamTypeCannotChange_AndExamCannotBeDeleted_OnceResultsExist()
    {
        var ali = await CreateStudentAsync("1", "A", FieldOfStudy.Sayisal);
        var exam = await CreateExamAsync(ExamType.Tyt);
        await _exams.SaveResultsAsync(exam, [Tyt(ali, 10, 0)]);

        var update = await _exams.UpdateAsync(exam, new SaveMockExamRequest { Name = "X", Type = ExamType.Ayt, ExamDate = new DateOnly(2026, 1, 1) });
        Assert.Equal(Application.Common.Models.ResultErrorType.Conflict, update.ErrorType);

        Assert.False((await _exams.DeleteAsync(exam)).IsSuccess);
        Assert.False((await _students.DeleteAsync(ali)).IsSuccess);

        Assert.True((await _exams.DeleteResultAsync(exam, ali)).IsSuccess);
        _context.ChangeTracker.Clear(); // web isteklerinde her işlem ayrı bir DbContext kullanır
        Assert.True((await _exams.DeleteAsync(exam)).IsSuccess);
    }

    [Fact]
    public async Task Analytics_ExamAnalysisAndStudentReport()
    {
        var ali = await CreateStudentAsync("1", "A", FieldOfStudy.Sayisal);
        var ayse = await CreateStudentAsync("2", "B", FieldOfStudy.Sayisal);
        var first = await CreateExamAsync(ExamType.Tyt, new DateOnly(2026, 10, 1));
        var second = await CreateExamAsync(ExamType.Tyt, new DateOnly(2026, 11, 1));

        await _exams.SaveResultsAsync(first, [Tyt(ali, 15, 0), Tyt(ayse, 20, 0)]);   // 60 net → 50, 80 net → 66.67
        await _exams.SaveResultsAsync(second, [Tyt(ali, 18, 0), Tyt(ayse, 10, 0)]);  // 72 net → 60, 40 net → 33.33
        _context.ChangeTracker.Clear();

        var analysis = (await _analytics.GetExamAnalysisAsync(second)).Data!;
        Assert.Equal(2, analysis.ParticipantCount);
        Assert.Equal(46.67m, analysis.AverageScore);
        Assert.Equal(["12-A", "12-B"], analysis.Sections.Select(s => s.Group));
        Assert.Equal(4, analysis.Subjects.Count);
        Assert.Equal(1, analysis.Distribution.Single(b => b.Label == "20-40").Count);
        Assert.Equal(1, analysis.Distribution.Single(b => b.Label == "60-80").Count);

        var report = (await _analytics.GetStudentReportAsync(ali)).Data!;
        Assert.Equal(2, report.History.Count);
        Assert.Equal(10m, report.TytTrend);
        Assert.Equal(55m, report.TytAverageScore);
        Assert.Equal(2, report.History[0].Rank);
        Assert.Equal(1, report.History[1].Rank);
        Assert.Empty(report.AytSubjects);

        var dashboard = (await _analytics.GetDashboardAsync()).Data!;
        Assert.Equal(2, dashboard.ActiveStudentCount);
        Assert.Equal(46.67m, dashboard.LastTytAverageScore);
        var attention = Assert.Single(dashboard.NeedsAttention);
        Assert.Equal(ayse, attention.StudentId);
    }

    // ---------------------------------------------------------------- helpers

    private async Task<Guid> CreateStudentAsync(string number, string section, FieldOfStudy field)
    {
        var result = await _students.CreateAsync(new CreateStudentRequest
        {
            StudentNumber = number,
            FirstName = "Öğrenci",
            LastName = number,
            Email = $"ogrenci{number}@example.com",
            GradeLevel = 12,
            Section = section,
            Field = field
        });
        Assert.True(result.IsSuccess, result.Message);
        return result.Data!.Id;
    }

    private async Task<Guid> CreateExamAsync(ExamType type, DateOnly? date = null)
    {
        var result = await _exams.CreateAsync(new SaveMockExamRequest { Name = $"{type} Deneme", Type = type, ExamDate = date ?? new DateOnly(2026, 12, 1) });
        Assert.True(result.IsSuccess, result.Message);
        return result.Data!.Id;
    }

    /// <summary>Dört TYT testinin her birinde aynı doğru/yanlış sayısı (Sosyal ve Fen 20 soruluk).</summary>
    private static SaveExamResultRequest Tyt(Guid studentId, int correct, int wrong) => new()
    {
        StudentId = studentId,
        Subjects =
        [
            new() { Subject = ExamSubject.TytTurkce, Correct = correct, Wrong = wrong },
            new() { Subject = ExamSubject.TytSosyal, Correct = Math.Min(correct, 20), Wrong = Math.Min(wrong, 20 - Math.Min(correct, 20)) },
            new() { Subject = ExamSubject.TytMatematik, Correct = correct, Wrong = wrong },
            new() { Subject = ExamSubject.TytFen, Correct = Math.Min(correct, 20), Wrong = Math.Min(wrong, 20 - Math.Min(correct, 20)) }
        ]
    };
}
