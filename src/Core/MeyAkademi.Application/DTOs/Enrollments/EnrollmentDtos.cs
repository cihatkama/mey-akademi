using System.ComponentModel.DataAnnotations;
using MeyAkademi.Domain.Enums;

namespace MeyAkademi.Application.DTOs.Enrollments;

public sealed record EnrollmentDto(
    Guid Id,
    Guid StudentId,
    Guid CourseId,
    DateTime EnrolledAtUtc,
    EnrollmentStatus Status,
    decimal? Grade,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed class CreateEnrollmentRequest
{
    [Required]
    public Guid? StudentId { get; init; }

    [Required]
    public Guid? CourseId { get; init; }
}

public sealed class UpdateEnrollmentRequest
{
    [Required, EnumDataType(typeof(EnrollmentStatus))]
    public EnrollmentStatus? Status { get; init; }

    [Range(typeof(decimal), "0", "100")]
    public decimal? Grade { get; init; }
}
