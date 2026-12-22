using System.ComponentModel.DataAnnotations;

namespace MeyAkademi.Application.DTOs.Departments;

public sealed record DepartmentDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed class SaveDepartmentRequest
{
    [Required, StringLength(20)]
    public string Code { get; init; } = string.Empty;

    [Required, StringLength(150)]
    public string Name { get; init; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; init; }
}
