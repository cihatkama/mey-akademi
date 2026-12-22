using MeyAkademi.Domain.Entities;
using MeyAkademi.Domain.Enums;
using MeyAkademi.Domain.Scoring;
using MeyAkademi.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace MeyAkademi.Persistence.Seeds;

/// <summary>
/// Demo amaçlı, tekrarlanabilir (sabit tohumlu) öğrenci ve deneme verisi üretir:
/// son <see cref="DemoDataOptions.Years"/> eğitim yılı, her yıl bir 12. sınıf dönemi ve o dönemin denemeleri.
/// Veritabanında hiç deneme yoksa çalışır; aksi halde hiçbir şey yapmaz.
/// </summary>
public sealed class DemoDataSeeder(ApplicationDbContext context, DemoDataOptions options)
{
    private static readonly string[] MaleNames =
    [
        "Ahmet", "Mehmet", "Mustafa", "Ali", "Hüseyin", "Hasan", "İbrahim", "Emre", "Burak", "Can", "Eren", "Yusuf",
        "Ömer", "Kerem", "Berk", "Arda", "Efe", "Mert", "Barış", "Onur", "Kaan", "Deniz", "Emir", "Furkan", "Serkan",
        "Oğuz", "Tolga", "Umut", "Batuhan", "Alperen", "Enes", "Yiğit", "Doruk", "Selim", "Tuna"
    ];

    private static readonly string[] FemaleNames =
    [
        "Ayşe", "Fatma", "Zeynep", "Elif", "Merve", "Esra", "Büşra", "Selin", "Ece", "Defne", "Zehra", "Ebru", "İrem",
        "Nisa", "Ela", "Yağmur", "Melis", "Damla", "Sude", "Ceren", "Gizem", "Buse", "Aslı", "Derya", "Hande", "Pelin",
        "Simge", "Nehir", "Azra", "Duru", "Beren", "İlayda", "Rabia", "Sena", "Tuana"
    ];

    private static readonly string[] LastNames =
    [
        "Yılmaz", "Kaya", "Demir", "Çelik", "Şahin", "Yıldız", "Yıldırım", "Öztürk", "Aydın", "Özdemir", "Arslan",
        "Doğan", "Kılıç", "Aslan", "Çetin", "Kara", "Koç", "Kurt", "Özkan", "Şimşek", "Polat", "Korkmaz", "Erdoğan",
        "Güneş", "Aksoy", "Avcı", "Taş", "Bulut", "Kaplan", "Turan", "Ateş", "Tekin", "Güler", "Yalçın", "Bozkurt",
        "Uçar", "Acar", "Keskin", "Özer", "Ünal", "Karaca", "Erdem", "Çakır", "Toprak", "Sarı", "Uysal", "Altun"
    ];

    private static readonly string[] Publishers =
    [
        "Limit Yayınları", "345 Yayınları", "Bilgi Sarmal", "Apotemi", "Endemik", "Karekök", "Hız ve Renk",
        "Çap Yayınları", "Orijinal", "Yayın Denizi", "Kurum İçi"
    ];

    /// <summary>Şube → alan: A-C SAY, D-E EA, F-G SÖZ, H DİL.</summary>
    private static readonly (string Section, FieldOfStudy Field)[] Sections =
    [
        ("A", FieldOfStudy.Sayisal), ("B", FieldOfStudy.Sayisal), ("C", FieldOfStudy.Sayisal),
        ("D", FieldOfStudy.EsitAgirlik), ("E", FieldOfStudy.EsitAgirlik),
        ("F", FieldOfStudy.Sozel), ("G", FieldOfStudy.Sozel),
        ("H", FieldOfStudy.Dil)
    ];

    public async Task<DemoSeedSummary> SeedAsync(DateOnly today, CancellationToken cancellationToken = default)
    {
        if (await context.MockExams.IgnoreQueryFilters().AnyAsync(cancellationToken))
            return new DemoSeedSummary(0, 0, 0, Skipped: true);

        var random = new Random(options.RandomSeed);
        var previousDetect = context.ChangeTracker.AutoDetectChangesEnabled;
        context.ChangeTracker.AutoDetectChangesEnabled = false;

        // Eğitim yılı Eylül'de başlar; bugün Eylül'den önceyse içinde bulunulan yıl bir önceki Eylül'de başlamıştır.
        var currentStartYear = today.Month >= 9 ? today.Year : today.Year - 1;
        var firstStartYear = currentStartYear - options.Years + 1;
        var studentsPerYear = options.TotalStudents / options.Years;

        int studentCount = 0, examCount = 0, resultCount = 0;
        try
        {
            for (var startYear = firstStartYear; startYear <= currentStartYear; startYear++)
            {
                var isCurrent = startYear == currentStartYear;
                var cohortSize = startYear == currentStartYear
                    ? options.TotalStudents - studentsPerYear * (options.Years - 1)
                    : studentsPerYear;

                var students = CreateCohort(random, startYear, cohortSize, isCurrent);
                var exams = CreateExams(random, startYear);

                context.Students.AddRange(students.Select(s => s.Student));
                context.MockExams.AddRange(exams.Select(e => e.Exam));
                await context.SaveChangesAsync(cancellationToken);
                context.ChangeTracker.Clear();
                studentCount += students.Count;
                examCount += exams.Count;

                var batch = new List<ExamResult>(5000);
                foreach (var (exam, difficulty, progress) in exams)
                {
                    // Henüz yapılmamış (ileri tarihli) denemelere sonuç girilmez.
                    if (exam.ExamDate > today)
                        continue;

                    foreach (var profile in students)
                    {
                        if (random.NextDouble() > options.AttendanceRate)
                            continue;

                        var result = CreateResult(random, exam, profile, difficulty, progress);
                        if (result is null)
                            continue;

                        batch.Add(result);
                        if (batch.Count >= 5000)
                            resultCount += await FlushAsync(batch, cancellationToken);
                    }
                }

                resultCount += await FlushAsync(batch, cancellationToken);
            }
        }
        finally
        {
            context.ChangeTracker.AutoDetectChangesEnabled = previousDetect;
        }

        return new DemoSeedSummary(studentCount, examCount, resultCount, Skipped: false);
    }

    private async Task<int> FlushAsync(List<ExamResult> batch, CancellationToken cancellationToken)
    {
        if (batch.Count == 0)
            return 0;

        context.ExamResults.AddRange(batch);
        await context.SaveChangesAsync(cancellationToken);
        context.ChangeTracker.Clear();
        var count = batch.Count;
        batch.Clear();
        return count;
    }

    private static List<StudentProfile> CreateCohort(Random random, int startYear, int size, bool isCurrent)
    {
        var profiles = new List<StudentProfile>(size);
        var graduationYear = startYear + 1;
        for (var i = 0; i < size; i++)
        {
            var (section, field) = Sections[i % Sections.Length];
            var female = random.NextDouble() < 0.5;
            var firstName = Pick(random, female ? FemaleNames : MaleNames);
            var lastName = Pick(random, LastNames);
            var number = $"{graduationYear}{i + 1:000}";

            var student = new Student
            {
                StudentNumber = number,
                FirstName = firstName,
                LastName = lastName,
                Email = $"ogr{number}@demo.meyakademi.local",
                PhoneNumber = Phone(random),
                DateOfBirth = new DateOnly(startYear - 17, random.Next(1, 13), random.Next(1, 29)),
                EnrollmentDate = new DateOnly(startYear, 9, random.Next(8, 16)),
                Status = isCurrent ? StudentStatus.Active : StudentStatus.Graduated,
                GradeLevel = 12,
                Section = section,
                Field = field,
                ParentName = $"{Pick(random, random.NextDouble() < 0.5 ? FemaleNames : MaleNames)} {lastName}",
                ParentPhone = Phone(random)
            };

            // Öğrencinin genel düzeyi ve testlere göre güçlü/zayıf yanları.
            var ability = Math.Clamp(Normal(random, 0.48, 0.16), 0.08, 0.95);
            var offsets = Enum.GetValues<ExamSubject>().ToDictionary(s => s, _ => Normal(random, 0, 0.08));
            // Alanına ait testlerde biraz daha güçlü.
            foreach (var s in YksScoring.ScoredSubjects(ExamType.Ayt, field))
                offsets[s] += 0.05;
            var growth = Math.Clamp(Normal(random, 0.14, 0.07), -0.05, 0.3);

            profiles.Add(new StudentProfile(student, ability, offsets, growth));
        }

        return profiles;
    }

    /// <summary>Eylül ortasından Mayıs sonuna yaklaşık haftalık aralıklarla 30 TYT ve 20 AYT denemesi.</summary>
    private List<(MockExam Exam, double Difficulty, double Progress)> CreateExams(Random random, int startYear)
    {
        var exams = new List<(MockExam, double, double)>(options.ExamsPerYear);
        var first = new DateOnly(startYear, 9, 20);
        var last = new DateOnly(startYear + 1, 5, 31);
        var span = last.DayNumber - first.DayNumber;
        var aytCount = (int)Math.Round(options.ExamsPerYear * 0.4);
        int tytNo = 0, aytNo = 0;

        for (var i = 0; i < options.ExamsPerYear; i++)
        {
            var progress = options.ExamsPerYear == 1 ? 0 : (double)i / (options.ExamsPerYear - 1);
            var date = first.AddDays((int)Math.Round(span * progress));
            // AYT denemeleri dönemin ikinci yarısında yoğunlaşır.
            var remaining = options.ExamsPerYear - i;
            var aytLeft = aytCount - aytNo;
            var isAyt = aytLeft > 0 && (progress > 0.1 && (i % 5 is 1 or 3) || aytLeft >= remaining);
            var type = isAyt ? ExamType.Ayt : ExamType.Tyt;
            var no = isAyt ? ++aytNo : ++tytNo;
            var publisher = Pick(random, Publishers);

            exams.Add((new MockExam
            {
                Name = $"{startYear}-{startYear + 1} {YksScoring.TypeName(type)} Deneme {no}",
                Type = type,
                ExamDate = date,
                Publisher = publisher
            }, Normal(random, 0, 0.035), progress));
        }

        return exams;
    }

    private static ExamResult? CreateResult(Random random, MockExam exam, StudentProfile profile, double difficulty, double progress)
    {
        var field = profile.Student.Field;
        // AYT'de öğrenci yalnızca alanının testlerini çözer; DİL öğrencileri AYT'ye girmez.
        var subjects = exam.Type == ExamType.Tyt ? YksScoring.SubjectsOf(ExamType.Tyt) : YksScoring.ScoredSubjects(ExamType.Ayt, field);
        if (subjects.Count == 0)
            return null;

        var result = new ExamResult { MockExamId = exam.Id, StudentId = profile.Student.Id };
        var dayForm = Normal(random, 0, 0.035);
        foreach (var subject in subjects)
        {
            var questions = YksScoring.QuestionCount(subject);
            // AYT, TYT'den daha zordur.
            var p = profile.Ability + profile.Offsets[subject] + profile.Growth * progress - difficulty + dayForm
                    + Normal(random, 0, 0.035) - (exam.Type == ExamType.Ayt ? 0.08 : 0);
            p = Math.Clamp(p, 0.02, 0.98);

            var attempted = (int)Math.Round(questions * Math.Clamp(0.45 + 0.5 * p + Normal(random, 0, 0.05), 0.1, 1));
            var correct = (int)Math.Round(attempted * Math.Clamp(0.3 + 0.68 * p + Normal(random, 0, 0.04), 0.05, 1));
            correct = Math.Clamp(correct, 0, attempted);

            result.Subjects.Add(new SubjectResult { Subject = subject, Correct = correct, Wrong = attempted - correct });
        }

        return result;
    }

    private static string Phone(Random random) =>
        $"05{random.Next(30, 56)} {random.Next(100, 1000)} {random.Next(10, 100)} {random.Next(10, 100)}";

    private static string Pick(Random random, string[] items) => items[random.Next(items.Length)];

    private static double Normal(Random random, double mean, double stdDev)
    {
        // Box-Muller
        var u1 = 1.0 - random.NextDouble();
        var u2 = random.NextDouble();
        return mean + stdDev * Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2);
    }

    private sealed record StudentProfile(Student Student, double Ability, Dictionary<ExamSubject, double> Offsets, double Growth);
}

public sealed class DemoDataOptions
{
    public const string SectionName = "DemoData";

    /// <summary>true ise ve veritabanında hiç deneme yoksa uygulama açılışında demo veri üretilir.</summary>
    public bool Enabled { get; set; }

    public int Years { get; set; } = 10;
    public int TotalStudents { get; set; } = 2000;
    public int ExamsPerYear { get; set; } = 50;
    public double AttendanceRate { get; set; } = 0.92;
    public int RandomSeed { get; set; } = 2026;
}

public sealed record DemoSeedSummary(int Students, int Exams, int Results, bool Skipped);
