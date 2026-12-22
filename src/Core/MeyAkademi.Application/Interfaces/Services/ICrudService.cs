using MeyAkademi.Application.Common.Models;

namespace MeyAkademi.Application.Interfaces.Services;

public interface ICrudService<TDto, in TCreate, in TUpdate>
{
    Task<Result<IReadOnlyList<TDto>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Result<TDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<TDto>> CreateAsync(TCreate request, CancellationToken cancellationToken = default);
    Task<Result<TDto>> UpdateAsync(Guid id, TUpdate request, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
