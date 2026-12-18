using MeyAkademi.Application.Common.Models;
using MeyAkademi.Application.DTOs.Exams;
using MeyAkademi.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace MeyAkademi.WebAPI.Controllers;

/// <summary>TYT-AYT deneme sınavları, sonuçları ve analizleri.</summary>
[Route("api/mock-exams")]
public class MockExamsController(IMockExamService service, IAnalyticsService analytics)
    : CrudControllerBase<IMockExamService, MockExamDto, SaveMockExamRequest, SaveMockExamRequest>(service)
{
    protected override Guid GetId(MockExamDto dto) => dto.Id;

    [HttpGet("{id:guid}/results")]
    [ProducesResponseType(typeof(Result), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetResults(Guid id, CancellationToken cancellationToken) =>
        FromResult(await Service.GetResultsAsync(id, cancellationToken));

    /// <summary>Bir ya da daha çok öğrencinin doğru/yanlış sayılarını ekler veya günceller.</summary>
    [HttpPut("{id:guid}/results")]
    [ProducesResponseType(typeof(Result), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Result), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SaveResults(Guid id, [FromBody] List<SaveExamResultRequest> results, CancellationToken cancellationToken) =>
        FromResult(await Service.SaveResultsAsync(id, results, cancellationToken));

    [HttpDelete("{id:guid}/results/{studentId:guid}")]
    [ProducesResponseType(typeof(Result), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteResult(Guid id, Guid studentId, CancellationToken cancellationToken) =>
        FromResult(await Service.DeleteResultAsync(id, studentId, cancellationToken));

    [HttpGet("{id:guid}/analysis")]
    [ProducesResponseType(typeof(Result), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAnalysis(Guid id, CancellationToken cancellationToken) =>
        FromResult(await analytics.GetExamAnalysisAsync(id, cancellationToken));
}
