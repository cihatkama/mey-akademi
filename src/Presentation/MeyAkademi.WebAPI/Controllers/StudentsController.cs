using MeyAkademi.Application.DTOs.Students;
using MeyAkademi.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace MeyAkademi.WebAPI.Controllers;

public class StudentsController(IStudentService service, IAnalyticsService analytics)
    : CrudControllerBase<IStudentService, StudentDto, CreateStudentRequest, UpdateStudentRequest>(service)
{
    protected override Guid GetId(StudentDto dto) => dto.Id;

    /// <summary>Öğrencinin deneme geçmişi, ders bazında ortalamaları ve gelişimi.</summary>
    [HttpGet("{id:guid}/report")]
    public async Task<IActionResult> GetReport(Guid id, CancellationToken cancellationToken) =>
        FromResult(await analytics.GetStudentReportAsync(id, cancellationToken));
}
