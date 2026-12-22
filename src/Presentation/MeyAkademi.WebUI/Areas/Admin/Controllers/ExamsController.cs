using MeyAkademi.Application.DTOs.Exams;
using MeyAkademi.Application.Interfaces.Services;
using MeyAkademi.Domain.Enums;
using MeyAkademi.Domain.Scoring;
using MeyAkademi.Persistence.Identity;
using MeyAkademi.WebUI.Areas.Admin.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeyAkademi.WebUI.Areas.Admin.Controllers;

public class ExamsController(IMockExamService exams, IStudentService students, IAnalyticsService analytics) : AdminControllerBase
{
    [HttpGet("/admin/denemeler")]
    public async Task<IActionResult> Index(int? donem, CancellationToken cancellationToken)
    {
        var all = (await exams.GetAllAsync(cancellationToken)).Data ?? [];
        var years = all.Select(e => SchoolYear(e.ExamDate)).Distinct().OrderDescending().ToList();

        // Varsayılan: sonuç girilmiş en son eğitim yılı (yoksa en son yıl).
        var selected = donem
            ?? all.Where(e => e.ResultCount > 0).Select(e => (int?)SchoolYear(e.ExamDate)).Max()
            ?? years.FirstOrDefault();

        ViewData["Years"] = years;
        ViewData["SelectedYear"] = selected;
        return View(all.Where(e => years.Count == 0 || SchoolYear(e.ExamDate) == selected).ToList());
    }

    /// <summary>Eğitim yılının başladığı yıl (Eylül-Ağustos).</summary>
    internal static int SchoolYear(DateOnly date) => date.Month >= 9 ? date.Year : date.Year - 1;

    [HttpGet("/admin/denemeler/yeni")]
    public IActionResult Create() =>
        View("Form", new ExamFormViewModel { ExamDate = DateOnly.FromDateTime(DateTime.Today), Type = ExamType.Tyt });

    [HttpPost("/admin/denemeler/yeni")]
    public async Task<IActionResult> Create(ExamFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await exams.CreateAsync(model.ToRequest(), cancellationToken);
        if (!result.IsSuccess)
        {
            AddErrors(result);
            return View("Form", model);
        }

        Flash(result);
        return RedirectToAction(nameof(Results), new { id = result.Data!.Id });
    }

    [HttpGet("/admin/denemeler/{id:guid}/duzenle")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var result = await exams.GetByIdAsync(id, cancellationToken);
        if (!result.IsSuccess)
            return NotFoundPage(result.Message!);

        var exam = result.Data!;
        return View("Form", new ExamFormViewModel
        {
            Id = exam.Id,
            Name = exam.Name,
            Type = exam.Type,
            ExamDate = exam.ExamDate,
            Publisher = exam.Publisher,
            HasResults = exam.ResultCount > 0
        });
    }

    [HttpPost("/admin/denemeler/{id:guid}/duzenle")]
    public async Task<IActionResult> Edit(Guid id, ExamFormViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await exams.UpdateAsync(id, model.ToRequest(), cancellationToken);
        if (!result.IsSuccess)
        {
            AddErrors(result);
            return View("Form", model);
        }

        Flash(result);
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost("/admin/denemeler/{id:guid}/sil")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        Flash(await exams.DeleteAsync(id, cancellationToken));
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/admin/denemeler/{id:guid}/sonuclar")]
    public async Task<IActionResult> Results(Guid id, string? sinif, CancellationToken cancellationToken)
    {
        var model = await BuildEntryModel(id, sinif, cancellationToken);
        return model is null ? NotFoundPage("Deneme sınavı bulunamadı.") : View(model);
    }

    [HttpPost("/admin/denemeler/{id:guid}/sonuclar")]
    public async Task<IActionResult> Results(Guid id, string? sinif, List<ResultEntryRow> rows, CancellationToken cancellationToken)
    {
        var exam = await exams.GetByIdAsync(id, cancellationToken);
        if (!exam.IsSuccess)
            return NotFoundPage(exam.Message!);

        var subjects = YksScoring.SubjectsOf(exam.Data!.Type);
        var requests = rows
            .Where(r => !r.IsEmpty)
            .Select(r => new SaveExamResultRequest
            {
                StudentId = r.StudentId,
                // Boş bırakılan testler (ör. öğrencinin alanı dışındaki AYT testleri) çözülmemiş sayılır.
                Subjects = subjects
                    .Select((subject, i) => (subject, correct: r.Correct.ElementAtOrDefault(i), wrong: r.Wrong.ElementAtOrDefault(i)))
                    .Where(x => x.correct is not null || x.wrong is not null)
                    .Select(x => new SubjectAnswerRequest { Subject = x.subject, Correct = x.correct ?? 0, Wrong = x.wrong ?? 0 })
                    .ToList()
            })
            .ToList();

        if (requests.Count == 0)
        {
            TempData[ErrorKey] = "Kaydedilecek sonuç girilmedi.";
            return RedirectToAction(nameof(Results), new { id, sinif });
        }

        var result = await exams.SaveResultsAsync(id, requests, cancellationToken);
        if (!result.IsSuccess)
        {
            // Girilen değerler kaybolmasın diye formu aynı verilerle yeniden göster.
            AddErrors(result);
            var model = (await BuildEntryModel(id, sinif, cancellationToken))!;
            var posted = rows.ToDictionary(r => r.StudentId);
            foreach (var row in model.Rows)
            {
                if (posted.TryGetValue(row.StudentId, out var p))
                {
                    row.Correct = p.Correct;
                    row.Wrong = p.Wrong;
                }
            }

            return View(model);
        }

        Flash(result);
        return RedirectToAction(nameof(Results), new { id, sinif });
    }

    [HttpPost("/admin/denemeler/{id:guid}/sonuclar/{studentId:guid}/sil")]
    public async Task<IActionResult> DeleteResult(Guid id, Guid studentId, string? sinif, CancellationToken cancellationToken)
    {
        Flash(await exams.DeleteResultAsync(id, studentId, cancellationToken));
        return RedirectToAction(nameof(Results), new { id, sinif });
    }

    [HttpGet("/admin/denemeler/{id:guid}/analiz")]
    public async Task<IActionResult> Analysis(Guid id, CancellationToken cancellationToken)
    {
        var result = await analytics.GetExamAnalysisAsync(id, cancellationToken);
        return result.IsSuccess ? View(result.Data) : NotFoundPage(result.Message!);
    }

    private static SubjectScoreDto? Answer(ExamResultDto? result, ExamSubject subject) =>
        result?.Subjects.FirstOrDefault(x => x.Subject == subject && x.Answered);

    private async Task<ResultEntryViewModel?> BuildEntryModel(Guid id, string? className, CancellationToken cancellationToken)
    {
        var exam = await exams.GetByIdAsync(id, cancellationToken);
        if (!exam.IsSuccess)
            return null;

        var subjects = YksScoring.SubjectsOf(exam.Data!.Type);
        var existing = ((await exams.GetResultsAsync(id, cancellationToken)).Data ?? []).ToDictionary(r => r.StudentId);
        var allStudents = (await students.GetAllAsync(cancellationToken)).Data ?? [];

        // Aktif öğrenciler ve (durumu değişmiş olsa bile) bu denemede sonucu olanlar listelenir.
        var rows = allStudents
            .Where(s => s.Status == StudentStatus.Active || existing.ContainsKey(s.Id))
            .Where(s => string.IsNullOrWhiteSpace(className) || s.ClassName == className)
            .OrderBy(s => s.ClassName)
            .ThenBy(s => s.StudentNumber)
            .Select(s =>
            {
                existing.TryGetValue(s.Id, out var result);
                return new ResultEntryRow
                {
                    StudentId = s.Id,
                    StudentNumber = s.StudentNumber,
                    StudentName = s.FullName,
                    ClassName = s.ClassName,
                    Field = s.Field,
                    HasResult = result is not null,
                    Correct = subjects.Select(sub => Answer(result, sub)?.Correct).ToList(),
                    Wrong = subjects.Select(sub => Answer(result, sub)?.Wrong).ToList()
                };
            })
            .ToList();

        return new ResultEntryViewModel
        {
            Exam = exam.Data,
            Subjects = subjects,
            Classes = StudentsController.Classes(allStudents),
            ClassName = className,
            Rows = rows
        };
    }
}
