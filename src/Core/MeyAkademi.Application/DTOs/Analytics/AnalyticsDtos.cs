using MeyAkademi.Application.DTOs.Exams;
using MeyAkademi.Domain.Enums;

namespace MeyAkademi.Application.DTOs.Analytics;

/// <summary>Bir testin ortalama neti ve başarı yüzdesi (net / soru sayısı × 100).</summary>
public sealed record SubjectAverageDto(ExamSubject Subject, string SubjectName, int QuestionCount, decimal AverageNet, decimal SuccessRate);

/// <summary>Bir grubun (şube, alan) ortalaması.</summary>
public sealed record GroupAverageDto(string Group, int StudentCount, decimal AverageNet, decimal? AverageScore);

/// <summary>Puan dağılımındaki bir aralık, ör. 40-60.</summary>
public sealed record ScoreBucketDto(string Label, int Count);

public sealed record ExamAnalysisDto(
    MockExamDto Exam,
    int ParticipantCount,
    decimal? AverageScore,
    decimal? HighestScore,
    decimal? LowestScore,
    decimal AverageNet,
    IReadOnlyList<SubjectAverageDto> Subjects,
    IReadOnlyList<GroupAverageDto> Sections,
    IReadOnlyList<GroupAverageDto> Fields,
    IReadOnlyList<ScoreBucketDto> Distribution,
    IReadOnlyList<ExamResultDto> Ranking);

public sealed record StudentExamHistoryItemDto(
    Guid MockExamId,
    string ExamName,
    ExamType Type,
    DateOnly ExamDate,
    decimal TotalNet,
    decimal? Score,
    int Rank,
    int ParticipantCount,
    decimal? ExamAverageScore,
    IReadOnlyList<SubjectScoreDto> Subjects);

public sealed record StudentReportDto(
    DTOs.Students.StudentDto Student,
    IReadOnlyList<StudentExamHistoryItemDto> History,
    IReadOnlyList<SubjectAverageDto> TytSubjects,
    IReadOnlyList<SubjectAverageDto> AytSubjects,
    decimal? TytAverageScore,
    decimal? AytAverageScore,
    /// <summary>Son iki TYT denemesi arasındaki puan farkı.</summary>
    decimal? TytTrend,
    /// <summary>Son iki AYT denemesi arasındaki puan farkı.</summary>
    decimal? AytTrend,
    /// <summary>Başarı yüzdesi en düşük testler (çalışılması gereken konular).</summary>
    IReadOnlyList<SubjectAverageDto> WeakestSubjects);

public sealed record DashboardDto(
    int ActiveStudentCount,
    int ExamCount,
    int ResultCount,
    decimal? LastTytAverageScore,
    decimal? LastAytAverageScore,
    IReadOnlyList<MockExamDto> RecentExams,
    IReadOnlyList<GroupAverageDto> Sections,
    /// <summary>Son denemelerde ortalamanın en çok düştüğü öğrenciler (takip listesi).</summary>
    IReadOnlyList<StudentTrendDto> NeedsAttention);

public sealed record StudentTrendDto(Guid StudentId, string StudentName, string? ClassName, ExamType Type, decimal? PreviousScore, decimal? LastScore, decimal? Change);
