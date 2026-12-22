using MeyAkademi.Application.DTOs.Enrollments;
using MeyAkademi.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace MeyAkademi.WebAPI.Controllers;

public class EnrollmentsController(IEnrollmentService service)
    : CrudControllerBase<IEnrollmentService, EnrollmentDto, CreateEnrollmentRequest, UpdateEnrollmentRequest>(service)
{
    protected override Guid GetId(EnrollmentDto dto) => dto.Id;

    /// <summary>Tüm kayıtları veya öğrenci/ders bazında filtrelenmiş kayıtları listeler.</summary>
    [NonAction]
    public override Task<IActionResult> GetAll(CancellationToken cancellationToken) =>
        Filter(null, null, cancellationToken);

    [HttpGet]
    public async Task<IActionResult> Filter([FromQuery] Guid? studentId, [FromQuery] Guid? courseId, CancellationToken cancellationToken) =>
        FromResult(await Service.FindAsync(studentId, courseId, cancellationToken));
}
