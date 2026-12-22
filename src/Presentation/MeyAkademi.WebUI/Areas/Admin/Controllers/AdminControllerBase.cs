using MeyAkademi.Application.Common.Models;
using MeyAkademi.Persistence.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeyAkademi.WebUI.Areas.Admin.Controllers;

/// <summary>Yönetim paneli denetleyicilerinin ortak tabanı: yalnızca Yönetici ve Öğretmen rollerine açıktır.</summary>
[Area("Admin")]
[Authorize(Roles = Roles.Staff)]
[AutoValidateAntiforgeryToken]
public abstract class AdminControllerBase : Controller
{
    protected const string SuccessKey = "AdminSuccess";
    protected const string ErrorKey = "AdminError";

    protected void Flash(Result result)
    {
        if (result.IsSuccess)
            TempData[SuccessKey] = result.Message;
        else
            TempData[ErrorKey] = string.Join(" ", result.Errors.Prepend(result.Message));
    }

    /// <summary>Servis hatalarını formun üstünde gösterilmek üzere ModelState'e ekler.</summary>
    protected void AddErrors(Result result)
    {
        ModelState.AddModelError(string.Empty, result.Message ?? "İşlem başarısız.");
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error);
    }

    protected IActionResult NotFoundPage(string message)
    {
        TempData[ErrorKey] = message;
        return RedirectToAction("Index", "Dashboard");
    }
}
