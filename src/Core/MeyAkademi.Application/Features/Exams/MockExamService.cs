using MeyAkademi.Application.Common;
using MeyAkademi.Application.Common.Models;
using MeyAkademi.Application.DTOs.Exams;
using MeyAkademi.Application.Interfaces.Repositories;
using MeyAkademi.Application.Interfaces.Services;
using MeyAkademi.Domain.Entities;
using MeyAkademi.Domain.Scoring;

namespace MeyAkademi.Application.Features.Exams;

public sealed class MockExamService(IUnitOfWork unitOfWork) : IMockExamService
{
    private readonly IGenericRepository<MockExam> _exams = unitOfWork.Repository<MockExam>();
    private readonly IGenericRepository<ExamResult> _results = unitOfWork.Repository<ExamResult>();
    private readonly IGenericRepository<Student> _students = unitOfWork.Repository<Student>();

    public async Task<Result<IReadOnlyList<MockExamDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var exams = await _exams.GetAllAsync(cancellationToken);
        var results = await _results.GetAllAsync(cancellationToken);
        var students = (await _students.GetAllAsync(cancellationToken)).ToDictionary(s => s.Id);
        var byExam = results.ToLookup(r => r.MockExamId);

        var items = exams
            .OrderByDescending(e => e.ExamDate)
            .ThenBy(e => e.Name)
            .Select(e => ToDto(e, byExam[e.Id], students))
            .ToList();
        return Result<IReadOnlyList<MockExamDto>>.Success(items);
    }

    public async Task<Result<MockExamDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var exam = await _exams.GetByIdAsync(id, cancellationToken);
        if (exam is null)
            return Result<MockExamDto>.NotFound(Messages.NotFound("Deneme sınavı", id));

        var results = await _results.FindAsync(r => r.MockExamId == id, cancellationToken);
        var students = await StudentsOf(results, cancellationToken);
        return Result<MockExamDto>.Success(ToDto(exam, results, students));
    }

    public async Task<Result<MockExamDto>> CreateAsync(SaveMockExamRequest request, CancellationToken cancellationToken = default)
    {
        var exam = new MockExam();
        Apply(exam, request);
        await _exams.AddAsync(exam, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<MockExamDto>.Success(ToDto(exam, [], new Dictionary<Guid, Student>()), "Deneme sınavı oluşturuldu.");
    }

    public async Task<Result<MockExamDto>> UpdateAsync(Guid id, SaveMockExamRequest request, CancellationToken cancellationToken = default)
    {
        var exam = await _exams.GetByIdAsync(id, cancellationToken);
        if (exam is null)
            return Result<MockExamDto>.NotFound(Messages.NotFound("Deneme sınavı", id));

        if (request.Type != exam.Type && await _results.AnyAsync(r => r.MockExamId == id, cancellationToken))
            return Result<MockExamDto>.Conflict("Sonuç girilmiş bir denemenin türü (TYT/AYT) değiştirilemez.");

        Apply(exam, request);
        _exams.Update(exam);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var results = await _results.FindAsync(r => r.MockExamId == id, cancellationToken);
        return Result<MockExamDto>.Success(ToDto(exam, results, await StudentsOf(results, cancellationToken)), "Deneme sınavı güncellendi.");
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var exam = await _exams.GetByIdAsync(id, cancellationToken);
        if (exam is null)
            return Result.NotFound(Messages.NotFound("Deneme sınavı", id));

        if (await _results.AnyAsync(r => r.MockExamId == id, cancellationToken))
            return Result.Conflict("Bu denemeye sonuç girilmiş; önce sonuçları silin.");

        _exams.Remove(exam);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success("Deneme sınavı silindi.");
    }

    public async Task<Result<IReadOnlyList<ExamResultDto>>> GetResultsAsync(Guid examId, CancellationToken cancellationToken = default)
    {
        var exam = await _exams.GetByIdAsync(examId, cancellationToken);
        if (exam is null)
            return Result<IReadOnlyList<ExamResultDto>>.NotFound(Messages.NotFound("Deneme sınavı", examId));

        var results = await _results.FindAsync(r => r.MockExamId == examId, cancellationToken);
        var students = await StudentsOf(results, cancellationToken);
        return Result<IReadOnlyList<ExamResultDto>>.Success(ExamResultCalculator.Build(exam, results, students));
    }

    public async Task<Result<int>> SaveResultsAsync(Guid examId, IReadOnlyList<SaveExamResultRequest> results, CancellationToken cancellationToken = default)
    {
        var exam = await _exams.GetByIdAsync(examId, cancellationToken);
        if (exam is null)
            return Result<int>.NotFound(Messages.NotFound("Deneme sınavı", examId));

        if (results.Count == 0)
            return Result<int>.Failure("Kaydedilecek sonuç yok.");

        // Önce tüm satırları doğrula; bir hata varsa hiçbir şey kaydedilmez.
        var errors = new List<string>();
        var studentIds = results.Select(r => r.StudentId ?? Guid.Empty).ToList();
        if (studentIds.Count != studentIds.Distinct().Count())
            errors.Add("Aynı öğrenci için birden fazla sonuç gönderildi.");

        var students = (await _students.FindAsync(s => studentIds.Contains(s.Id), cancellationToken)).ToDictionary(s => s.Id);
        foreach (var row in results)
        {
            if (row.StudentId is not { } studentId || !students.TryGetValue(studentId, out var student))
            {
                errors.Add($"Öğrenci bulunamadı (Id: {row.StudentId}).");
                continue;
            }

            if (row.Subjects.Count == 0)
                errors.Add($"{student.FullName}: en az bir test sonucu girilmelidir.");

            if (row.Subjects.Select(s => s.Subject).Distinct().Count() != row.Subjects.Count)
                errors.Add($"{student.FullName}: aynı test birden fazla kez girildi.");

            foreach (var answer in row.Subjects)
            {
                if (answer.Subject is not { } subject || !Enum.IsDefined(subject))
                {
                    errors.Add($"{student.FullName}: geçersiz test.");
                    continue;
                }

                if (YksScoring.Validate(exam.Type, subject, answer.Correct, answer.Wrong) is { } error)
                    errors.Add($"{student.FullName} - {error}");
            }
        }

        if (errors.Count > 0)
            return Result<int>.Failure("Sonuçlar kaydedilemedi.", errors.ToArray());

        var existing = (await _results.FindAsync(r => r.MockExamId == examId && studentIds.Contains(r.StudentId), cancellationToken))
            .ToDictionary(r => r.StudentId, r => r.Id);

        foreach (var row in results)
        {
            var subjects = row.Subjects
                .Select(a => new SubjectResult { Subject = a.Subject!.Value, Correct = a.Correct, Wrong = a.Wrong })
                .ToList();

            if (existing.TryGetValue(row.StudentId!.Value, out var resultId))
            {
                var tracked = (await _results.GetByIdAsync(resultId, cancellationToken))!;
                tracked.Subjects.Clear();
                foreach (var subject in subjects)
                    tracked.Subjects.Add(subject);
                tracked.UpdatedAtUtc = DateTime.UtcNow;
            }
            else
            {
                await _results.AddAsync(new ExamResult
                {
                    MockExamId = examId,
                    StudentId = row.StudentId.Value,
                    Subjects = subjects
                }, cancellationToken);
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<int>.Success(results.Count, $"{results.Count} öğrencinin sonucu kaydedildi.");
    }

    public async Task<Result> DeleteResultAsync(Guid examId, Guid studentId, CancellationToken cancellationToken = default)
    {
        var match = await _results.FindAsync(r => r.MockExamId == examId && r.StudentId == studentId, cancellationToken);
        if (match.Count == 0)
            return Result.NotFound("Bu öğrencinin bu denemede sonucu bulunamadı.");

        var tracked = await _results.GetByIdAsync(match[0].Id, cancellationToken);
        _results.Remove(tracked!);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success("Sonuç silindi.");
    }

    private async Task<IReadOnlyDictionary<Guid, Student>> StudentsOf(IReadOnlyList<ExamResult> results, CancellationToken cancellationToken)
    {
        var ids = results.Select(r => r.StudentId).Distinct().ToList();
        return (await _students.FindAsync(s => ids.Contains(s.Id), cancellationToken)).ToDictionary(s => s.Id);
    }

    private static void Apply(MockExam exam, SaveMockExamRequest request)
    {
        exam.Name = request.Name.Trim();
        exam.Type = request.Type!.Value;
        exam.ExamDate = request.ExamDate!.Value;
        exam.Publisher = Normalize.Optional(request.Publisher);
    }

    private static MockExamDto ToDto(MockExam exam, IEnumerable<ExamResult> results, IReadOnlyDictionary<Guid, Student> students)
    {
        var list = results.Where(r => students.ContainsKey(r.StudentId)).ToList();
        var average = ExamResultCalculator.Average(list.Select(r => ExamResultCalculator.Score(exam.Type, students[r.StudentId].Field, r)));
        return new MockExamDto(exam.Id, exam.Name, exam.Type, exam.ExamDate, exam.Publisher, list.Count, average, exam.CreatedAtUtc, exam.UpdatedAtUtc);
    }
}
