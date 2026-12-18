using MeyAkademi.Application.Common.Models;
using MeyAkademi.Application.DTOs;

namespace MeyAkademi.Application.Interfaces.Services;

public interface IContactMessageService
{
    Task<Result<Guid>> CreateAsync(CreateContactMessageRequest request, CancellationToken cancellationToken = default);
}
