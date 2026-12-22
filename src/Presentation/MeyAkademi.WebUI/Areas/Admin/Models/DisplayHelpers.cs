using MeyAkademi.Domain.Enums;
using MeyAkademi.Domain.Scoring;

namespace MeyAkademi.WebUI.Areas.Admin.Models;

public static class DisplayHelpers
{
    public static string Field(FieldOfStudy? field) => YksScoring.FieldName(field);

    public static string Type(ExamType type) => YksScoring.TypeName(type);

    public static string Subject(ExamSubject subject) => YksScoring.SubjectName(subject);

    public static string Status(StudentStatus status) => status switch
    {
        StudentStatus.Active => "Aktif",
        StudentStatus.Suspended => "Askıda",
        StudentStatus.Graduated => "Mezun",
        StudentStatus.Withdrawn => "Ayrıldı",
        _ => status.ToString()
    };

    public static string Number(decimal? value) => value is null ? "-" : value.Value.ToString("0.##", Tr);

    public static string Date(DateOnly date) => date.ToString("d MMMM yyyy", Tr);

    public static string Trend(decimal? change) => change switch
    {
        null => "-",
        > 0 => "+" + Number(change),
        _ => Number(change)
    };

    public static string TrendClass(decimal? change) => change switch
    {
        > 0 => "text-success",
        < 0 => "text-danger",
        _ => "text-muted"
    };

    /// <summary>0-100 puana göre renk sınıfı.</summary>
    public static string ScoreClass(decimal? score) => score switch
    {
        null => "bg-secondary",
        >= 70 => "bg-success",
        >= 50 => "bg-primary",
        >= 30 => "bg-warning",
        _ => "bg-danger"
    };

    public static readonly System.Globalization.CultureInfo Tr = new("tr-TR");
}
