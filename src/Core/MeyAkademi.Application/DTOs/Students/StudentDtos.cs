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
    DateTime? UpdatedAtUtc,
    int? GradeLevel = null,
    string? Section = null,
    FieldOfStudy? Field = null,
    string? ParentName = null,
    string? ParentPhone = null)
{
    public string FullName => $"{FirstName} {LastName}";
    public string? ClassName => GradeLevel is null ? Section : Section is null ? GradeLevel.ToString() : $"{GradeLevel}-{Section}";
}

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

    /// <summary>Sınıf seviyesi (9-12).</summary>
    [Range(9, 12)]
    public int? GradeLevel { get; init; }

    /// <summary>Şube (ör. A).</summary>
    [StringLength(10)]
    public string? Section { get; init; }

    /// <summary>YKS alanı.</summary>
    [EnumDataType(typeof(FieldOfStudy))]
    public FieldOfStudy? Field { get; init; }

    [StringLength(200)]
    public string? ParentName { get; init; }

    [Phone, StringLength(30)]
    public string? ParentPhone { get; init; }
}

public sealed class UpdateStudentRequest : CreateStudentRequest
{
    [Required, EnumDataType(typeof(StudentStatus))]
    public StudentStatus? Status { get; init; }
}
