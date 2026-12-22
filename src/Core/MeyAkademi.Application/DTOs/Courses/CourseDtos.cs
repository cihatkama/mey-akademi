using System.ComponentModel.DataAnnotations;

namespace MeyAkademi.Application.DTOs.Courses;

public sealed record CourseDto(
    Guid Id,
    string Code,
    string Title,
    string? Description,
    int Credits,
    int Capacity,
    Guid DepartmentId,
    Guid? InstructorId,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed class SaveCourseRequest
{
    [Required, StringLength(20)]
    public string Code { get; init; } = string.Empty;

    [Required, StringLength(200)]
    public string Title { get; init; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; init; }

    [Range(0, 30)]
    public int Credits { get; init; }

    [Range(1, 1000)]
    public int Capacity { get; init; }

    [Required]
    public Guid? DepartmentId { get; init; }

    public Guid? InstructorId { get; init; }
}
