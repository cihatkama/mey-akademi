using MeyAkademi.Domain.Common;
using MeyAkademi.Domain.Enums;

namespace MeyAkademi.Domain.Entities;

/// <summary>TYT ya da AYT formatında uygulanan deneme sınavı.</summary>
public class MockExam : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public ExamType Type { get; set; }
    public DateOnly ExamDate { get; set; }
    public string? Publisher { get; set; }

    public ICollection<ExamResult> Results { get; set; } = new List<ExamResult>();
}
