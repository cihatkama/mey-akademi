using System.ComponentModel.DataAnnotations;

namespace MeyAkademi.Application.DTOs.Instructors;

public sealed record InstructorDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    string? Title,
    DateOnly HireDate,
    Guid DepartmentId,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed class SaveInstructorRequest
{
    [Required, StringLength(100)]
    public string FirstName { get; init; } = string.Empty;

    [Required, StringLength(100)]
    public string LastName { get; init; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; init; } = string.Empty;

    [Phone, StringLength(30)]
    public string? PhoneNumber { get; init; }

    [StringLength(50)]
    public string? Title { get; init; }

    [Required]
    public DateOnly? HireDate { get; init; }

    [Required]
    public Guid? DepartmentId { get; init; }
}
