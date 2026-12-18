using MeyAkademi.Application.Common.Models;
using MeyAkademi.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace MeyAkademi.WebAPI.Controllers;

/// <summary>
/// Bir <see cref="ICrudService{TDto,TCreate,TUpdate}"/> üzerinden standart CRUD uç noktalarını sunar.
/// </summary>
public abstract class CrudControllerBase<TService, TDto, TCreate, TUpdate>(TService service) : BaseApiController
    where TService : ICrudService<TDto, TCreate, TUpdate>
    where TDto : class
{
    protected TService Service { get; } = service;

    protected abstract Guid GetId(TDto dto);

    [HttpGet]
    public virtual async Task<IActionResult> GetAll(CancellationToken cancellationToken) =>
        FromResult(await Service.GetAllAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        FromResult(await Service.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Result), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Result), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] TCreate request, CancellationToken cancellationToken) =>
        FromCreatedResult(await Service.CreateAsync(request, cancellationToken), nameof(GetById), dto => new { id = GetId(dto) });

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Result), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Result), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, [FromBody] TUpdate request, CancellationToken cancellationToken) =>
        FromResult(await Service.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(Result), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Result), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        FromResult(await Service.DeleteAsync(id, cancellationToken));
}
