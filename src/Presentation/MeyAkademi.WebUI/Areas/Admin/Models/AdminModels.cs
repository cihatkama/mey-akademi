using System.ComponentModel.DataAnnotations;
using MeyAkademi.Application.DTOs.Exams;
using MeyAkademi.Application.DTOs.Students;
using MeyAkademi.Domain.Enums;

namespace MeyAkademi.WebUI.Areas.Admin.Models;

public sealed class StudentListViewModel
{
    public IReadOnlyList<StudentDto> Students { get; init; } = [];
    public IReadOnlyList<string> Classes { get; init; } = [];
    public string? Search { get; init; }
    public string? ClassName { get; init; }
    public FieldOfStudy? Field { get; init; }
    public bool ShowInactive { get; init; }
}

public sealed class StudentFormViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Öğrenci no zorunludur."), StringLength(20)]
    [Display(Name = "Öğrenci no")]
    public string StudentNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ad zorunludur."), StringLength(100)]
    [Display(Name = "Ad")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur."), StringLength(100)]
    [Display(Name = "Soyad")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur."), EmailAddress(ErrorMessage = "Geçerli bir e-posta girin."), StringLength(256)]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon girin."), StringLength(30)]
    [Display(Name = "Telefon")]
    public string? PhoneNumber { get; set; }

    [Display(Name = "Doğum tarihi")]
    public DateOnly? DateOfBirth { get; set; }

    [Range(9, 12, ErrorMessage = "Sınıf 9 ile 12 arasında olmalıdır.")]
    [Display(Name = "Sınıf")]
    public int? GradeLevel { get; set; } = 12;

    [StringLength(10)]
    [Display(Name = "Şube")]
    public string? Section { get; set; }

    [Display(Name = "Alan")]
    public FieldOfStudy? Field { get; set; }

    [StringLength(200)]
    [Display(Name = "Veli adı soyadı")]
    public string? ParentName { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon girin."), StringLength(30)]
    [Display(Name = "Veli telefonu")]
    public string? ParentPhone { get; set; }

    [Display(Name = "Kayıt tarihi")]
    public DateOnly? EnrollmentDate { get; set; }

    [Display(Name = "Durum")]
    public StudentStatus Status { get; set; } = StudentStatus.Active;

    public static StudentFormViewModel From(StudentDto s) => new()
    {
        Id = s.Id,
        StudentNumber = s.StudentNumber,
        FirstName = s.FirstName,
        LastName = s.LastName,
        Email = s.Email,
        PhoneNumber = s.PhoneNumber,
        DateOfBirth = s.DateOfBirth,
        GradeLevel = s.GradeLevel,
        Section = s.Section,
        Field = s.Field,
        ParentName = s.ParentName,
        ParentPhone = s.ParentPhone,
        EnrollmentDate = s.EnrollmentDate,
        Status = s.Status
    };

    public UpdateStudentRequest ToRequest() => new()
    {
        StudentNumber = StudentNumber,
        FirstName = FirstName,
        LastName = LastName,
        Email = Email,
        PhoneNumber = PhoneNumber,
        DateOfBirth = DateOfBirth,
        EnrollmentDate = EnrollmentDate,
        GradeLevel = GradeLevel,
        Section = Section,
        Field = Field,
        ParentName = ParentName,
        ParentPhone = ParentPhone,
        Status = Status
    };
}

public sealed class ExamFormViewModel
{
    public Guid? Id { get; set; }
    public bool HasResults { get; set; }

    [Required(ErrorMessage = "Deneme adı zorunludur."), StringLength(150)]
    [Display(Name = "Deneme adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür seçin.")]
    [Display(Name = "Tür")]
    public ExamType? Type { get; set; }

    [Required(ErrorMessage = "Tarih zorunludur.")]
    [Display(Name = "Sınav tarihi")]
    public DateOnly? ExamDate { get; set; }

    [StringLength(150)]
    [Display(Name = "Yayınevi")]
    public string? Publisher { get; set; }

    public SaveMockExamRequest ToRequest() => new() { Name = Name, Type = Type, ExamDate = ExamDate, Publisher = Publisher };
}

/// <summary>Toplu sonuç girişi ekranında bir öğrencinin satırı.</summary>
public sealed class ResultEntryRow
{
    public Guid StudentId { get; set; }
    public string StudentNumber { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string? ClassName { get; set; }
    public FieldOfStudy? Field { get; set; }
    public bool HasResult { get; set; }

    /// <summary>Denemenin testleriyle aynı sırada doğru sayıları.</summary>
    public List<int?> Correct { get; set; } = [];

    /// <summary>Denemenin testleriyle aynı sırada yanlış sayıları.</summary>
    public List<int?> Wrong { get; set; } = [];

    public bool IsEmpty => Correct.All(c => c is null) && Wrong.All(w => w is null);
}

public sealed class ResultEntryViewModel
{
    public MockExamDto? Exam { get; set; }
    public IReadOnlyList<ExamSubject> Subjects { get; set; } = [];
    public IReadOnlyList<string> Classes { get; set; } = [];
    public string? ClassName { get; set; }
    public List<ResultEntryRow> Rows { get; set; } = [];
}
