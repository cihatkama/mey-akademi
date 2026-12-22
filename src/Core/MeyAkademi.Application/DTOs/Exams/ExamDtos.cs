using System.ComponentModel.DataAnnotations;
using MeyAkademi.Domain.Enums;

namespace MeyAkademi.Application.DTOs.Exams;

public sealed record MockExamDto(
    Guid Id,
    string Name,
    ExamType Type,
    DateOnly ExamDate,
    string? Publisher,
    int ResultCount,
    decimal? AverageScore,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed class SaveMockExamRequest
{
    [Required, StringLength(150)]
    public string Name { get; init; } = string.Empty;

    [Required, EnumDataType(typeof(ExamType))]
    public ExamType? Type { get; init; }

    [Required]
    public DateOnly? ExamDate { get; init; }

    [StringLength(150)]
    public string? Publisher { get; init; }
}

public sealed record SubjectScoreDto(
    ExamSubject Subject,
    string SubjectName,
    int QuestionCount,
    int Correct,
    int Wrong,
    decimal Net,
    /// <summary>Öğrenci bu testi çözdü mü (ör. AYT'de yalnızca alan testleri çözülür).</summary>
    bool Answered = true);

public sealed record ExamResultDto(
    Guid Id,
    Guid MockExamId,
    Guid StudentId,
    string StudentNumber,
    string StudentName,
    string? ClassName,
    FieldOfStudy? Field,
    IReadOnlyList<SubjectScoreDto> Subjects,
    decimal TotalNet,
    decimal? Score,
    int? Rank);

public sealed class SubjectAnswerRequest
{
    [Required, EnumDataType(typeof(ExamSubject))]
    public ExamSubject? Subject { get; init; }

    [Range(0, 40)]
    public int Correct { get; init; }

    [Range(0, 40)]
    public int Wrong { get; init; }
}

public sealed class SaveExamResultRequest
{
    [Required]
    public Guid? StudentId { get; init; }

    [Required, MinLength(1)]
    public List<SubjectAnswerRequest> Subjects { get; init; } = [];
}
