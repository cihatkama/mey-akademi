using MeyAkademi.Domain.Common;
using MeyAkademi.Domain.Enums;

namespace MeyAkademi.Domain.Entities;

public class Student : BaseEntity
{
    public string StudentNumber { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public DateOnly EnrollmentDate { get; set; }
    public StudentStatus Status { get; set; } = StudentStatus.Active;

    /// <summary>Sınıf seviyesi (ör. 12).</summary>
    public int? GradeLevel { get; set; }

    /// <summary>Şube (ör. A, B).</summary>
    public string? Section { get; set; }

    /// <summary>YKS alanı (SAY / EA / SÖZ / DİL).</summary>
    public FieldOfStudy? Field { get; set; }

    public string? ParentName { get; set; }
    public string? ParentPhone { get; set; }

    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<ExamResult> ExamResults { get; set; } = new List<ExamResult>();

    public string FullName => $"{FirstName} {LastName}";

    /// <summary>Sınıf ve şube, ör. "12-A".</summary>
    public string? ClassName => GradeLevel is null ? Section : Section is null ? GradeLevel.ToString() : $"{GradeLevel}-{Section}";
}
