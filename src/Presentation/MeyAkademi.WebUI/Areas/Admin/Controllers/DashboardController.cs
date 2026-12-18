using MeyAkademi.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace MeyAkademi.WebUI.Areas.Admin.Controllers;

public class DashboardController(IAnalyticsService analytics) : AdminControllerBase
{
    [HttpGet("/admin")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var result = await analytics.GetDashboardAsync(cancellationToken);
        return View(result.Data);
    }
}
