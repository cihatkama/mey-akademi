using MeyAkademi.Domain.Enums;
using MeyAkademi.Domain.Scoring;

namespace MeyAkademi.UnitTests.Exams;

public class YksScoringTests
{
    [Theory]
    [InlineData(30, 8, 28)]
    [InlineData(40, 0, 40)]
    [InlineData(0, 4, -1)]
    [InlineData(10, 3, 9.25)]
    public void Net_FourWrongCancelOneCorrect(int correct, int wrong, decimal expected) =>
        Assert.Equal(expected, YksScoring.Net(correct, wrong));

    [Fact]
    public void Score_Tyt_IsTotalNetOverAllQuestions()
    {
        // Türkçe 32 net, Sosyal 15, Temel Matematik 25, Fen 12 → 84 / 120 × 100 = 70
        var score = YksScoring.Score(ExamType.Tyt, FieldOfStudy.Sayisal,
        [
            (ExamSubject.TytTurkce, 32, 0),
            (ExamSubject.TytSosyal, 15, 0),
            (ExamSubject.TytMatematik, 25, 0),
            (ExamSubject.TytFen, 12, 0)
        ]);

        Assert.Equal(70m, score);
    }

    [Theory]
    [InlineData(FieldOfStudy.Sayisal, 37.5)]     // (Mat 30 + Fen 0) / 80
    [InlineData(FieldOfStudy.EsitAgirlik, 62.5)] // (Mat 30 + Edb 20) / 80
    [InlineData(FieldOfStudy.Sozel, 50)]         // (Edb 20 + Sos2 20) / 80
    public void Score_Ayt_UsesSubjectsOfStudentsField(FieldOfStudy field, decimal expected)
    {
        var score = YksScoring.Score(ExamType.Ayt, field,
        [
            (ExamSubject.AytMatematik, 30, 0),
            (ExamSubject.AytEdebiyatSosyal1, 20, 0),
            (ExamSubject.AytSosyal2, 20, 0)
        ]);

        Assert.Equal(expected, score);
    }

    [Theory]
    [InlineData(FieldOfStudy.Dil)]
    [InlineData(null)]
    public void Score_Ayt_WithoutScoredField_IsNull(FieldOfStudy? field) =>
        Assert.Null(YksScoring.Score(ExamType.Ayt, field, [(ExamSubject.AytMatematik, 30, 0)]));

    [Fact]
    public void Score_NegativeNet_IsZero() =>
        Assert.Equal(0m, YksScoring.Score(ExamType.Tyt, null, [(ExamSubject.TytTurkce, 0, 40)]));

    [Fact]
    public void Score_IsRoundedToTwoDecimals() =>
        // 10 / 120 × 100 = 8.333...
        Assert.Equal(8.33m, YksScoring.Score(ExamType.Tyt, null, [(ExamSubject.TytTurkce, 10, 0)]));

    [Theory]
    [InlineData(ExamSubject.TytSosyal, 15, 6)]      // 20 soruluk test
    [InlineData(ExamSubject.TytTurkce, 41, 0)]
    [InlineData(ExamSubject.TytTurkce, -1, 0)]
    [InlineData(ExamSubject.AytMatematik, 10, 0)]   // TYT denemesine AYT testi
    public void Validate_RejectsImpossibleAnswers(ExamSubject subject, int correct, int wrong) =>
        Assert.NotNull(YksScoring.Validate(ExamType.Tyt, subject, correct, wrong));

    [Fact]
    public void Validate_AcceptsFullTest() =>
        Assert.Null(YksScoring.Validate(ExamType.Tyt, ExamSubject.TytSosyal, 18, 2));
}
