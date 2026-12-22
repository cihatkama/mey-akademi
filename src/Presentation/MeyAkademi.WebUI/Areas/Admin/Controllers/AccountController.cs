using MeyAkademi.Persistence.Identity;
using MeyAkademi.WebUI.Areas.Admin.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MeyAkademi.WebUI.Areas.Admin.Controllers;

[Area("Admin")]
[AutoValidateAntiforgeryToken]
public class AccountController(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager) : Controller
{
    [AllowAnonymous]
    [HttpGet("/admin/giris")]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return LocalRedirect(SafeReturnUrl(returnUrl));

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost("/admin/giris")]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await userManager.FindByEmailAsync(model.Email.Trim());
        if (user is not null)
        {
            var result = await signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
            if (result.Succeeded)
            {
                if (!(await userManager.GetRolesAsync(user)).Intersect(Roles.All).Any())
                {
                    await signInManager.SignOutAsync();
                    ModelState.AddModelError(string.Empty, "Bu hesabın yönetim paneline erişim yetkisi yok.");
                    return View(model);
                }

                return LocalRedirect(SafeReturnUrl(model.ReturnUrl));
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, "Çok sayıda hatalı deneme yapıldı. Hesap 10 dakika kilitlendi.");
                return View(model);
            }
        }

        ModelState.AddModelError(string.Empty, "E-posta ya da şifre hatalı.");
        return View(model);
    }

    [Authorize]
    [HttpPost("/admin/cikis")]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return Redirect("/admin/giris");
    }

    [Authorize(Roles = Roles.Staff)]
    [HttpGet("/admin/sifre")]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [Authorize(Roles = Roles.Staff)]
    [HttpPost("/admin/sifre")]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await userManager.GetUserAsync(User);
        if (user is null)
            return Redirect("/admin/giris");

        var result = await userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await signInManager.RefreshSignInAsync(user);
        TempData["AdminSuccess"] = "Şifreniz değiştirildi.";
        return Redirect("/admin");
    }

    [AllowAnonymous]
    [HttpGet("/admin/yetkisiz")]
    public IActionResult AccessDenied() => View();

    private string SafeReturnUrl(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) && returnUrl.StartsWith("/admin", StringComparison.OrdinalIgnoreCase)
            ? returnUrl
            : "/admin";
}
