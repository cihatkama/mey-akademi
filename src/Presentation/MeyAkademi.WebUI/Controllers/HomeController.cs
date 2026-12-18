using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MeyAkademi.Application.DTOs;
using MeyAkademi.Application.Interfaces.Services;
using MeyAkademi.WebUI.Models;

namespace MeyAkademi.WebUI.Controllers;

public class HomeController : Controller
{
    private readonly IContactMessageService _contactMessageService;
    private readonly ILogger<HomeController> _logger;

    public HomeController(IContactMessageService contactMessageService, ILogger<HomeController> logger)
    {
        _contactMessageService = contactMessageService;
        _logger = logger;
    }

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
    public async Task<IActionResult> Contact(string? fullName, string? email, string? subject, string? message, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _contactMessageService.CreateAsync(
                new CreateContactMessageRequest(fullName, email, subject, message), cancellationToken);

            if (!result.IsSuccess)
            {
                TempData["ErrorMessage"] = string.Join(" ", result.Errors.Prepend(result.Message));
                return RedirectToAction(nameof(Contact));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "İletişim formu mesajı kaydedilemedi.");
            TempData["ErrorMessage"] = "Mesajınız şu anda iletilemedi. Lütfen daha sonra tekrar deneyiniz veya bizi telefonla arayınız.";
            return RedirectToAction(nameof(Contact));
        }

        TempData["SuccessMessage"] = $"Sayın {fullName?.Trim()}, mesajınız başarıyla alındı. Eğitim danışmanlarımız en kısa sürede sizinle iletişime geçecektir.";
        return RedirectToAction(nameof(Contact));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
