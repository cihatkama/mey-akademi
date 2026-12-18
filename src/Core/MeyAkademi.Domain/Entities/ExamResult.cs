using MeyAkademi.Domain.Common;
using MeyAkademi.Domain.Enums;
using MeyAkademi.Domain.Scoring;

namespace MeyAkademi.Domain.Entities;

/// <summary>
/// Bir öğrencinin bir deneme sınavındaki sonucu. Yalnızca doğru/yanlış sayıları saklanır;
/// net ve 0-100 puan her zaman <see cref="YksScoring"/> ile öğrencinin güncel alanına göre hesaplanır.
/// </summary>
public class ExamResult : BaseEntity
{
    public Guid MockExamId { get; set; }
    public MockExam? MockExam { get; set; }

    public Guid StudentId { get; set; }
    public Student? Student { get; set; }

    public ICollection<SubjectResult> Subjects { get; set; } = new List<SubjectResult>();
}

/// <summary>Bir testteki doğru/yanlış sayıları.</summary>
public class SubjectResult
{
    public ExamSubject Subject { get; set; }
    public int Correct { get; set; }
    public int Wrong { get; set; }

    public decimal Net => YksScoring.Net(Correct, Wrong);
}
