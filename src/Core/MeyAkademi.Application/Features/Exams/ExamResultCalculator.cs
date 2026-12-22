using MeyAkademi.Application.DTOs.Exams;
using MeyAkademi.Domain.Entities;
using MeyAkademi.Domain.Enums;
using MeyAkademi.Domain.Scoring;

namespace MeyAkademi.Application.Features.Exams;

/// <summary>Kayıtlı doğru/yanlış sayılarından net, puan ve sıralama üretir.</summary>
internal static class ExamResultCalculator
{
    public static IReadOnlyList<SubjectScoreDto> Subjects(ExamType type, ExamResult result) =>
        YksScoring.SubjectsOf(type)
            .Select(subject =>
            {
                var answer = result.Subjects.FirstOrDefault(s => s.Subject == subject);
                var correct = answer?.Correct ?? 0;
                var wrong = answer?.Wrong ?? 0;
                return new SubjectScoreDto(subject, YksScoring.SubjectName(subject), YksScoring.QuestionCount(subject),
                    correct, wrong, YksScoring.Net(correct, wrong), answer is not null);
            })
            .ToList();

    public static decimal? Score(ExamType type, FieldOfStudy? field, ExamResult result) =>
        YksScoring.Score(type, field, result.Subjects.Select(s => (s.Subject, s.Correct, s.Wrong)));

    /// <summary>
    /// Sonuçları puana (yoksa toplam nete) göre sıralar ve sıra numarası verir.
    /// Eşit puanlı öğrenciler aynı sırayı alır.
    /// </summary>
    public static IReadOnlyList<ExamResultDto> Build(MockExam exam, IEnumerable<ExamResult> results, IReadOnlyDictionary<Guid, Student> students)
    {
        var rows = results
            .Where(r => students.ContainsKey(r.StudentId))
            .Select(r =>
            {
                var student = students[r.StudentId];
                var subjects = Subjects(exam.Type, r);
                return new ExamResultDto(r.Id, r.MockExamId, r.StudentId, student.StudentNumber, student.FullName,
                    student.ClassName, student.Field, subjects, subjects.Sum(s => s.Net), Score(exam.Type, student.Field, r), null);
            })
            .OrderByDescending(r => r.Score ?? -1)
            .ThenByDescending(r => r.TotalNet)
            .ThenBy(r => r.StudentName, StringComparer.Create(new System.Globalization.CultureInfo("tr-TR"), true))
            .ToList();

        var ranked = new List<ExamResultDto>(rows.Count);
        for (var i = 0; i < rows.Count; i++)
        {
            var rank = i > 0 && rows[i].Score == rows[i - 1].Score && rows[i].TotalNet == rows[i - 1].TotalNet
                ? ranked[i - 1].Rank
                : i + 1;
            ranked.Add(rows[i] with { Rank = rank });
        }

        return ranked;
    }

    public static decimal? Average(IEnumerable<decimal?> values)
    {
        var list = values.Where(v => v.HasValue).Select(v => v!.Value).ToList();
        return list.Count == 0 ? null : Math.Round(list.Average(), 2, MidpointRounding.AwayFromZero);
    }

    public static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
