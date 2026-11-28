using MeyAkademi.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;

namespace MeyAkademi.WebAPI.Controllers;

public class HealthController : BaseApiController
{
    [HttpGet]
    public IActionResult Get()
    {
        var status = new
        {
            Service = "MeyAkademi.WebAPI",
            Status = "Healthy",
            TimestampUtc = DateTime.UtcNow
        };

        return Ok(Result<object>.Success(status, "Sistem aktif ve çalışıyor."));
    }
}
