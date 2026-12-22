using MeyAkademi.Domain.Common;
using MeyAkademi.Domain.Enums;

namespace MeyAkademi.Domain.Entities;

public class Enrollment : BaseEntity
{
    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public Guid CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public DateTime EnrolledAtUtc { get; set; } = DateTime.UtcNow;
    public EnrollmentStatus Status { get; set; } = EnrollmentStatus.Active;

    /// <summary>0-100 arası başarı notu; ders tamamlanmadan önce boştur.</summary>
    public decimal? Grade { get; set; }
}
