using MeyAkademi.Persistence.Identity;
using MeyAkademi.WebUI.Areas.Admin.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MeyAkademi.WebUI.Areas.Admin.Controllers;

/// <summary>Panel kullanıcılarının (yönetici ve öğretmen) yönetimi; yalnızca yöneticilere açıktır.</summary>
[Authorize(Roles = Roles.Admin)]
public class UsersController(UserManager<ApplicationUser> userManager) : AdminControllerBase
{
    [HttpGet("/admin/kullanicilar")]
    public async Task<IActionResult> Index()
    {
        var currentId = userManager.GetUserId(User);
        var users = await userManager.Users.OrderBy(u => u.FullName).ToListAsync();
        var items = new List<UserListItem>();
        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            var role = roles.Contains(Roles.Admin) ? Roles.Admin : roles.FirstOrDefault() ?? "-";
            items.Add(new UserListItem(user.Id, user.FullName, user.Email ?? "-", role,
                user.LockoutEnd is { } end && end > DateTimeOffset.UtcNow, user.Id.ToString() == currentId));
        }

        ViewData["NewUser"] = new CreateUserViewModel();
        return View(items);
    }

    [HttpPost("/admin/kullanicilar")]
    public async Task<IActionResult> Create(CreateUserViewModel model)
    {
        if (!Roles.All.Contains(model.Role))
            ModelState.AddModelError(nameof(model.Role), "Geçersiz rol.");

        if (ModelState.IsValid)
        {
            var user = new ApplicationUser
            {
                FullName = model.FullName.Trim(),
                Email = model.Email.Trim(),
                UserName = model.Email.Trim(),
                EmailConfirmed = true
            };

            var created = await userManager.CreateAsync(user, model.Password);
            if (created.Succeeded)
            {
                await userManager.AddToRoleAsync(user, model.Role);
                TempData[SuccessKey] = $"{user.FullName} ({Roles.DisplayName(model.Role)}) eklendi.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in created.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
        }

        TempData[ErrorKey] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Kullanıcının panele erişimini kapatır ya da yeniden açar.</summary>
    [HttpPost("/admin/kullanicilar/{id:guid}/erisim")]
    public async Task<IActionResult> ToggleAccess(Guid id)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return RedirectToAction(nameof(Index));

        if (user.Id.ToString() == userManager.GetUserId(User))
        {
            TempData[ErrorKey] = "Kendi erişiminizi kapatamazsınız.";
            return RedirectToAction(nameof(Index));
        }

        var locked = user.LockoutEnd is { } end && end > DateTimeOffset.UtcNow;
        await userManager.SetLockoutEnabledAsync(user, true);
        await userManager.SetLockoutEndDateAsync(user, locked ? null : DateTimeOffset.MaxValue);
        if (!locked)
            await userManager.UpdateSecurityStampAsync(user);

        TempData[SuccessKey] = locked ? $"{user.FullName} için erişim açıldı." : $"{user.FullName} için erişim kapatıldı.";
        return RedirectToAction(nameof(Index));
    }
}
