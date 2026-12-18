using MeyAkademi.Application.DTOs.Students;
using MeyAkademi.Application.Interfaces.Services;
using MeyAkademi.Domain.Enums;
using MeyAkademi.WebUI.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace MeyAkademi.WebUI.Areas.Admin.Controllers;

public class StudentsController(IStudentService students, IAnalyticsService analytics) : AdminControllerBase
{
    [HttpGet("/admin/ogrenciler")]
    public async Task<IActionResult> Index(string? q, string? sinif, FieldOfStudy? alan, bool tumu, CancellationToken cancellationToken)
    {
        var all = (await students.GetAllAsync(cancellationToken)).Data ?? [];
        IEnumerable<StudentDto> filtered = all;

        if (!tumu)
            filtered = filtered.Where(s => s.Status == StudentStatus.Active);
        if (!string.IsNullOrWhiteSpace(sinif))
            filtered = filtered.Where(s => s.ClassName == sinif);
        if (alan is not null)
            filtered = filtered.Where(s => s.Field == alan);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            filtered = filtered.Where(s =>
                s.FullName.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                s.StudentNumber.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        return View(new StudentListViewModel
        {
            Students = filtered
                .OrderBy(s => s.ClassName)
                .ThenBy(s => s.StudentNumber)
                .ToList(),
            Classes = Classes(all),
            Search = q,
            ClassName = sinif,
            Field = alan,
            ShowInactive = tumu
        });
    }

    [HttpGet("/admin/ogrenciler/{id:guid}")]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var report = await analytics.GetStudentReportAsync(id, cancellationToken);
        return report.IsSuccess ? View(report.Data) : NotFoundPage(report.Message!);
    }

    [HttpGet("/admin/ogrenciler/yeni")]
    public IActionResult Create() => View("Form", new StudentFormViewModel());

    [HttpPost("/admin/ogrenciler/yeni")]
    public async Task<IActionResult> Create(StudentFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await students.CreateAsync(model.ToRequest(), cancellationToken);
        if (!result.IsSuccess)
        {
            AddErrors(result);
            return View("Form", model);
        }

        // Yeni öğrenci her zaman aktif başlar; formda farklı bir durum seçildiyse uygula.
        if (model.Status != StudentStatus.Active)
            await students.UpdateAsync(result.Data!.Id, model.ToRequest(), cancellationToken);

        Flash(result);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/admin/ogrenciler/{id:guid}/duzenle")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var result = await students.GetByIdAsync(id, cancellationToken);
        return result.IsSuccess ? View("Form", StudentFormViewModel.From(result.Data!)) : NotFoundPage(result.Message!);
    }

    [HttpPost("/admin/ogrenciler/{id:guid}/duzenle")]
    public async Task<IActionResult> Edit(Guid id, StudentFormViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await students.UpdateAsync(id, model.ToRequest(), cancellationToken);
        if (!result.IsSuccess)
        {
            AddErrors(result);
            return View("Form", model);
        }

        Flash(result);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/ogrenciler/{id:guid}/sil")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        Flash(await students.DeleteAsync(id, cancellationToken));
        return RedirectToAction(nameof(Index));
    }

    internal static IReadOnlyList<string> Classes(IEnumerable<StudentDto> students) =>
        students
            .Select(s => s.ClassName)
            .OfType<string>()
            .Distinct()
            .Order(StringComparer.Create(DisplayHelpers.Tr, true))
            .ToList();
}
