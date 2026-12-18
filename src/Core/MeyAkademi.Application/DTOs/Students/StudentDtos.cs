using System.ComponentModel.DataAnnotations;
using MeyAkademi.Domain.Enums;

namespace MeyAkademi.Application.DTOs.Students;

public sealed record StudentDto(
    Guid Id,
    string StudentNumber,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    DateOnly? DateOfBirth,
    DateOnly EnrollmentDate,
    StudentStatus Status,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public class CreateStudentRequest
{
    [Required, StringLength(20)]
    public string StudentNumber { get; init; } = string.Empty;

    [Required, StringLength(100)]
    public string FirstName { get; init; } = string.Empty;

    [Required, StringLength(100)]
    public string LastName { get; init; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; init; } = string.Empty;

    [Phone, StringLength(30)]
    public string? PhoneNumber { get; init; }

    public DateOnly? DateOfBirth { get; init; }

    /// <summary>Boş bırakılırsa bugünün tarihi kullanılır.</summary>
    public DateOnly? EnrollmentDate { get; init; }
}

public sealed class UpdateStudentRequest : CreateStudentRequest
{
    [Required, EnumDataType(typeof(StudentStatus))]
    public StudentStatus? Status { get; init; }
}
