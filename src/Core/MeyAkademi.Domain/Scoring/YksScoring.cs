using MeyAkademi.Domain.Enums;

namespace MeyAkademi.Domain.Scoring;

/// <summary>
/// TYT-AYT formatındaki deneme sınavlarının net ve 0-100 puan hesapları.
/// Net, ÖSYM kuralıyla hesaplanır: 4 yanlış 1 doğruyu götürür.
/// Puan, puan türüne dahil testlerin toplam netinin soru sayısına oranıdır (0-100).
/// </summary>
public static class YksScoring
{
    public const decimal WrongPenalty = 0.25m;

    private static readonly IReadOnlyDictionary<ExamSubject, int> QuestionCounts = new Dictionary<ExamSubject, int>
    {
        [ExamSubject.TytTurkce] = 40,
        [ExamSubject.TytSosyal] = 20,
        [ExamSubject.TytMatematik] = 40,
        [ExamSubject.TytFen] = 20,
        [ExamSubject.AytEdebiyatSosyal1] = 40,
        [ExamSubject.AytSosyal2] = 40,
        [ExamSubject.AytMatematik] = 40,
        [ExamSubject.AytFen] = 40
    };

    private static readonly IReadOnlyList<ExamSubject> TytSubjects =
        [ExamSubject.TytTurkce, ExamSubject.TytSosyal, ExamSubject.TytMatematik, ExamSubject.TytFen];

    private static readonly IReadOnlyList<ExamSubject> AytSubjects =
        [ExamSubject.AytEdebiyatSosyal1, ExamSubject.AytSosyal2, ExamSubject.AytMatematik, ExamSubject.AytFen];

    public static IReadOnlyList<ExamSubject> SubjectsOf(ExamType type) => type == ExamType.Tyt ? TytSubjects : AytSubjects;

    public static int QuestionCount(ExamSubject subject) => QuestionCounts[subject];

    public static ExamType TypeOf(ExamSubject subject) => (int)subject < 10 ? ExamType.Tyt : ExamType.Ayt;

    public static decimal Net(int correct, int wrong) => correct - wrong * WrongPenalty;

    /// <summary>Puan türüne dahil olan testler. DİL alanı için AYT puanı (YDT ayrı sınavdır) hesaplanmaz.</summary>
    public static IReadOnlyList<ExamSubject> ScoredSubjects(ExamType type, FieldOfStudy? field)
    {
        if (type == ExamType.Tyt)
            return TytSubjects;

        return field switch
        {
            FieldOfStudy.Sayisal => [ExamSubject.AytMatematik, ExamSubject.AytFen],
            FieldOfStudy.EsitAgirlik => [ExamSubject.AytMatematik, ExamSubject.AytEdebiyatSosyal1],
            FieldOfStudy.Sozel => [ExamSubject.AytEdebiyatSosyal1, ExamSubject.AytSosyal2],
            _ => []
        };
    }

    /// <summary>Doğru ve yanlış sayılarının testin soru sayısını aşmadığını doğrular.</summary>
    public static string? Validate(ExamType type, ExamSubject subject, int correct, int wrong)
    {
        if (TypeOf(subject) != type)
            return $"{SubjectName(subject)} testi {TypeName(type)} denemesine ait değil.";
        if (correct < 0 || wrong < 0)
            return $"{SubjectName(subject)}: doğru ve yanlış sayıları negatif olamaz.";
        var count = QuestionCount(subject);
        if (correct + wrong > count)
            return $"{SubjectName(subject)}: doğru + yanlış toplamı {count} soruyu aşamaz.";
        return null;
    }

    /// <summary>
    /// 0-100 puanı hesaplar. Negatif net 0 kabul edilir. Puan türü hesaplanamıyorsa (ör. DİL alanında AYT) null döner.
    /// </summary>
    public static decimal? Score(ExamType type, FieldOfStudy? field, IEnumerable<(ExamSubject Subject, int Correct, int Wrong)> answers)
    {
        var scored = ScoredSubjects(type, field);
        if (scored.Count == 0)
            return null;

        var bySubject = answers.ToDictionary(a => a.Subject, a => Net(a.Correct, a.Wrong));
        var net = scored.Sum(s => bySubject.GetValueOrDefault(s));
        var questions = scored.Sum(QuestionCount);
        var score = Math.Max(0m, net) / questions * 100m;
        return Math.Round(score, 2, MidpointRounding.AwayFromZero);
    }

    public static string TypeName(ExamType type) => type == ExamType.Tyt ? "TYT" : "AYT";

    public static string FieldName(FieldOfStudy? field) => field switch
    {
        FieldOfStudy.Sayisal => "SAY",
        FieldOfStudy.EsitAgirlik => "EA",
        FieldOfStudy.Sozel => "SÖZ",
        FieldOfStudy.Dil => "DİL",
        _ => "-"
    };

    public static string SubjectName(ExamSubject subject) => subject switch
    {
        ExamSubject.TytTurkce => "Türkçe",
        ExamSubject.TytSosyal => "Sosyal Bilimler",
        ExamSubject.TytMatematik => "Temel Matematik",
        ExamSubject.TytFen => "Fen Bilimleri",
        ExamSubject.AytEdebiyatSosyal1 => "Edebiyat-Sosyal 1",
        ExamSubject.AytSosyal2 => "Sosyal Bilimler 2",
        ExamSubject.AytMatematik => "Matematik",
        ExamSubject.AytFen => "Fen Bilimleri",
        _ => subject.ToString()
    };
}
