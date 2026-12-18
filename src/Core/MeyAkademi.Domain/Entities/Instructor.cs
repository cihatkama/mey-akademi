using MeyAkademi.Domain.Common;

namespace MeyAkademi.Domain.Entities;

public class Instructor : BaseEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }

    /// <summary>Akademik unvan (ör. "Dr.", "Doç. Dr.", "Öğr. Gör.").</summary>
    public string? Title { get; set; }

    public DateOnly HireDate { get; set; }

    public Guid DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    public ICollection<Course> Courses { get; set; } = new List<Course>();

    public string FullName => $"{FirstName} {LastName}";
}
