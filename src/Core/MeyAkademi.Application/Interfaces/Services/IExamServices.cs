using MeyAkademi.Application.Common.Models;
using MeyAkademi.Application.DTOs.Analytics;
using MeyAkademi.Application.DTOs.Exams;

namespace MeyAkademi.Application.Interfaces.Services;

public interface IMockExamService : ICrudService<MockExamDto, SaveMockExamRequest, SaveMockExamRequest>
{
    Task<Result<IReadOnlyList<ExamResultDto>>> GetResultsAsync(Guid examId, CancellationToken cancellationToken = default);

    /// <summary>Birden çok öğrencinin sonucunu tek seferde ekler ya da günceller. Bir satır hatalıysa hiçbiri kaydedilmez.</summary>
    Task<Result<int>> SaveResultsAsync(Guid examId, IReadOnlyList<SaveExamResultRequest> results, CancellationToken cancellationToken = default);

    Task<Result> DeleteResultAsync(Guid examId, Guid studentId, CancellationToken cancellationToken = default);
}

public interface IAnalyticsService
{
    Task<Result<DashboardDto>> GetDashboardAsync(CancellationToken cancellationToken = default);
    Task<Result<ExamAnalysisDto>> GetExamAnalysisAsync(Guid examId, CancellationToken cancellationToken = default);
    Task<Result<StudentReportDto>> GetStudentReportAsync(Guid studentId, CancellationToken cancellationToken = default);
}
