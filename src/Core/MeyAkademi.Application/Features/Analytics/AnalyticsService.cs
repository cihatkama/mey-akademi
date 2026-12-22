using MeyAkademi.Application.Common;
using MeyAkademi.Application.Common.Models;
using MeyAkademi.Application.DTOs.Analytics;
using MeyAkademi.Application.DTOs.Exams;
using MeyAkademi.Application.Features.Exams;
using MeyAkademi.Application.Interfaces.Repositories;
using MeyAkademi.Application.Interfaces.Services;
using MeyAkademi.Application.Mappings;
using MeyAkademi.Domain.Entities;
using MeyAkademi.Domain.Enums;
using MeyAkademi.Domain.Scoring;

namespace MeyAkademi.Application.Features.Analytics;

public sealed class AnalyticsService(IUnitOfWork unitOfWork) : IAnalyticsService
{
    private static readonly (string Label, decimal Min, decimal Max)[] Buckets =
        [("0-20", 0, 20), ("20-40", 20, 40), ("40-60", 40, 60), ("60-80", 60, 80), ("80-100", 80, 100.01m)];

    private readonly IGenericRepository<MockExam> _exams = unitOfWork.Repository<MockExam>();
    private readonly IGenericRepository<ExamResult> _results = unitOfWork.Repository<ExamResult>();
    private readonly IGenericRepository<Student> _students = unitOfWork.Repository<Student>();

    public async Task<Result<DashboardDto>> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var exams = await _exams.GetAllAsync(cancellationToken);
        var results = await _results.GetAllAsync(cancellationToken);
        var students = (await _students.GetAllAsync(cancellationToken)).ToDictionary(s => s.Id);
        var resultsByExam = results.ToLookup(r => r.MockExamId);

        var rankedByExam = exams.ToDictionary(e => e.Id, e => ExamResultCalculator.Build(e, resultsByExam[e.Id], students));
        var examDtos = exams
            .OrderByDescending(e => e.ExamDate)
            .Select(e => ToExamDto(e, rankedByExam[e.Id]))
            .ToList();
        var activeIds = students.Values.Where(s => s.Status == StudentStatus.Active).Select(s => s.Id).ToHashSet();

        decimal? LastAverage(ExamType type) => examDtos.FirstOrDefault(e => e.Type == type && e.ResultCount > 0)?.AverageScore;

        // Şube ortalamaları: aktif öğrencilerin tüm deneme sonuçları üzerinden (mezunlar karışmasın diye).
        var allRows = rankedByExam.Values.SelectMany(r => r).Where(r => activeIds.Contains(r.StudentId)).ToList();
        var sections = GroupAverages(allRows, r => r.ClassName ?? "Şubesiz");

        var attention = new List<StudentTrendDto>();
        foreach (var type in new[] { ExamType.Tyt, ExamType.Ayt })
        {
            // Her öğrencinin bu türdeki puanları, deneme tarihine göre sıralı.
            var scoresByStudent = exams
                .Where(e => e.Type == type)
                .OrderBy(e => e.ExamDate).ThenBy(e => e.CreatedAtUtc)
                .SelectMany(e => rankedByExam[e.Id])
                .Where(r => r.Score.HasValue && activeIds.Contains(r.StudentId))
                .GroupBy(r => r.StudentId)
                .ToDictionary(g => g.Key, g => g.Select(r => r.Score).ToList());

            foreach (var (studentId, scores) in scoresByStudent)
            {
                var student = students[studentId];
                if (scores.Count < 2)
                    continue;

                var change = scores[^1] - scores[^2];
                if (change < 0)
                    attention.Add(new StudentTrendDto(student.Id, student.FullName, student.ClassName, type, scores[^2], scores[^1], change));
            }
        }

        return Result<DashboardDto>.Success(new DashboardDto(
            students.Values.Count(s => s.Status == StudentStatus.Active),
            exams.Count,
            results.Count,
            LastAverage(ExamType.Tyt),
            LastAverage(ExamType.Ayt),
            examDtos.Where(e => e.ResultCount > 0).Take(5).ToList(),
            sections,
            attention.OrderBy(a => a.Change).Take(10).ToList()));
    }

    public async Task<Result<ExamAnalysisDto>> GetExamAnalysisAsync(Guid examId, CancellationToken cancellationToken = default)
    {
        var exam = await _exams.GetByIdAsync(examId, cancellationToken);
        if (exam is null)
            return Result<ExamAnalysisDto>.NotFound(Messages.NotFound("Deneme sınavı", examId));

        var results = await _results.FindAsync(r => r.MockExamId == examId, cancellationToken);
        var ids = results.Select(r => r.StudentId).ToList();
        var students = (await _students.FindAsync(s => ids.Contains(s.Id), cancellationToken)).ToDictionary(s => s.Id);
        var ranking = ExamResultCalculator.Build(exam, results, students);
        var scores = ranking.Where(r => r.Score.HasValue).Select(r => r.Score!.Value).ToList();

        var analysis = new ExamAnalysisDto(
            ToExamDto(exam, ranking),
            ranking.Count,
            ExamResultCalculator.Average(ranking.Select(r => r.Score)),
            scores.Count == 0 ? null : scores.Max(),
            scores.Count == 0 ? null : scores.Min(),
            ranking.Count == 0 ? 0 : ExamResultCalculator.Round(ranking.Average(r => r.TotalNet)),
            SubjectAverages(YksScoring.SubjectsOf(exam.Type), ranking.SelectMany(r => r.Subjects)),
            GroupAverages(ranking, r => r.ClassName ?? "Şubesiz"),
            GroupAverages(ranking, r => YksScoring.FieldName(r.Field)),
            Buckets.Select(b => new ScoreBucketDto(b.Label, scores.Count(s => s >= b.Min && s < b.Max))).ToList(),
            ranking);

        return Result<ExamAnalysisDto>.Success(analysis);
    }

    public async Task<Result<StudentReportDto>> GetStudentReportAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var student = await _students.GetByIdAsync(studentId, cancellationToken);
        if (student is null)
            return Result<StudentReportDto>.NotFound(Messages.NotFound("Öğrenci", studentId));

        var own = await _results.FindAsync(r => r.StudentId == studentId, cancellationToken);
        var examIds = own.Select(r => r.MockExamId).ToList();
        var exams = await _exams.FindAsync(e => examIds.Contains(e.Id), cancellationToken);

        // Sıralama için aynı denemelere giren tüm öğrencilerin sonuçları gerekir.
        var allResults = await _results.FindAsync(r => examIds.Contains(r.MockExamId), cancellationToken);
        var participantIds = allResults.Select(r => r.StudentId).Distinct().ToList();
        var students = (await _students.FindAsync(s => participantIds.Contains(s.Id), cancellationToken)).ToDictionary(s => s.Id);
        var resultsByExam = allResults.ToLookup(r => r.MockExamId);

        var history = exams
            .OrderBy(e => e.ExamDate)
            .ThenBy(e => e.CreatedAtUtc)
            .Select(e =>
            {
                var ranking = ExamResultCalculator.Build(e, resultsByExam[e.Id], students);
                var mine = ranking.First(r => r.StudentId == studentId);
                return new StudentExamHistoryItemDto(e.Id, e.Name, e.Type, e.ExamDate, mine.TotalNet, mine.Score,
                    mine.Rank!.Value, ranking.Count, ExamResultCalculator.Average(ranking.Select(r => r.Score)), mine.Subjects);
            })
            .ToList();

        var tyt = history.Where(h => h.Type == ExamType.Tyt).ToList();
        var ayt = history.Where(h => h.Type == ExamType.Ayt).ToList();
        var tytSubjects = SubjectAverages(YksScoring.SubjectsOf(ExamType.Tyt), tyt.SelectMany(h => h.Subjects));
        // AYT'de yalnızca öğrencinin alanına dahil testler (girilmişse) değerlendirilir.
        var aytScored = YksScoring.ScoredSubjects(ExamType.Ayt, student.Field);
        var aytSubjects = SubjectAverages(
            YksScoring.SubjectsOf(ExamType.Ayt).Where(s => aytScored.Count == 0 || aytScored.Contains(s)),
            ayt.SelectMany(h => h.Subjects));

        var weakest = tytSubjects.Concat(aytSubjects)
            .OrderBy(s => s.SuccessRate)
            .Take(3)
            .ToList();

        return Result<StudentReportDto>.Success(new StudentReportDto(
            student.ToDto(),
            history,
            tytSubjects,
            aytSubjects,
            ExamResultCalculator.Average(tyt.Select(h => h.Score)),
            ExamResultCalculator.Average(ayt.Select(h => h.Score)),
            Trend(tyt),
            Trend(ayt),
            history.Count == 0 ? [] : weakest));
    }

    private static decimal? Trend(IReadOnlyList<StudentExamHistoryItemDto> items) =>
        items.Count < 2 || items[^1].Score is null || items[^2].Score is null ? null : items[^1].Score - items[^2].Score;

    private static IReadOnlyList<SubjectAverageDto> SubjectAverages(IEnumerable<ExamSubject> subjects, IEnumerable<SubjectScoreDto> scores)
    {
        // Çözülmemiş testler (ör. başka alanın AYT testleri) ortalamaya katılmaz.
        var bySubject = scores.Where(s => s.Answered).ToLookup(s => s.Subject);
        return subjects
            .Where(s => bySubject[s].Any())
            .Select(s =>
            {
                var averageNet = ExamResultCalculator.Round(bySubject[s].Average(x => x.Net));
                var count = YksScoring.QuestionCount(s);
                return new SubjectAverageDto(s, YksScoring.SubjectName(s), count, averageNet,
                    ExamResultCalculator.Round(Math.Max(0, averageNet) / count * 100));
            })
            .ToList();
    }

    private static IReadOnlyList<GroupAverageDto> GroupAverages(IEnumerable<ExamResultDto> rows, Func<ExamResultDto, string> key) =>
        rows.GroupBy(key)
            .Select(g => new GroupAverageDto(
                g.Key,
                g.Select(r => r.StudentId).Distinct().Count(),
                ExamResultCalculator.Round(g.Average(r => r.TotalNet)),
                ExamResultCalculator.Average(g.Select(r => r.Score))))
            .OrderBy(g => g.Group, StringComparer.Create(new System.Globalization.CultureInfo("tr-TR"), true))
            .ToList();

    private static MockExamDto ToExamDto(MockExam exam, IReadOnlyList<ExamResultDto> ranking) =>
        new(exam.Id, exam.Name, exam.Type, exam.ExamDate, exam.Publisher, ranking.Count,
            ExamResultCalculator.Average(ranking.Select(r => r.Score)), exam.CreatedAtUtc, exam.UpdatedAtUtc);
}
