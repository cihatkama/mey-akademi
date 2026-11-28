using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MeyAkademi.WebUI.Models;

namespace MeyAkademi.WebUI.Controllers;

public class HomeController : Controller
{
    [HttpGet("/")]
    public IActionResult Index()
    {
        ViewData["ActivePage"] = "Home";
        return View();
    }

    [HttpGet("/hakkimizda")]
    public IActionResult About()
    {
        ViewData["ActivePage"] = "About";
        return View();
    }

    [HttpGet("/vizyon-misyon")]
    public IActionResult VisionMission()
    {
        ViewData["ActivePage"] = "VisionMission";
        return View();
    }

    [HttpGet("/iletisim")]
    public IActionResult Contact()
    {
        ViewData["ActivePage"] = "Contact";
        return View();
    }

    [HttpPost("/iletisim")]
    [ValidateAntiForgeryToken]
    public IActionResult Contact(string fullName, string email, string subject, string message)
    {
        ViewData["ActivePage"] = "Contact";
        TempData["SuccessMessage"] = $"Sayın {fullName}, mesajınız başarıyla alındı. Eğitim danışmanlarımız en kısa sürede sizinle iletişime geçecektir.";
        return RedirectToAction(nameof(Contact));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
