using MeyAkademi.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;

namespace MeyAkademi.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public abstract class BaseApiController : ControllerBase
{
    /// <summary><see cref="Result"/> nesnesini uygun HTTP durum koduna çevirir.</summary>
    protected IActionResult FromResult(Result result) =>
        result.IsSuccess
            ? Ok(result)
            : result.ErrorType switch
            {
                ResultErrorType.NotFound => NotFound(result),
                ResultErrorType.Conflict => Conflict(result),
                _ => BadRequest(result)
            };

    /// <summary>Başarılı oluşturma işlemlerinde 201 Created döner.</summary>
    protected IActionResult FromCreatedResult<T>(Result<T> result, string actionName, Func<T, object> routeValues) =>
        result.IsSuccess
            ? CreatedAtAction(actionName, routeValues(result.Data!), result)
            : FromResult(result);
}
