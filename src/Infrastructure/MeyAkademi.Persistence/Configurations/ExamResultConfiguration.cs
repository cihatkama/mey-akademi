using MeyAkademi.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeyAkademi.Persistence.Configurations;

public class ExamResultConfiguration : BaseEntityConfiguration<ExamResult>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ExamResult> builder)
    {
        builder.ToTable("ExamResults");

        builder.HasOne(r => r.MockExam)
            .WithMany(e => e.Results)
            .HasForeignKey(r => r.MockExamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Student)
            .WithMany(s => s.ExamResults)
            .HasForeignKey(r => r.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Bir öğrencinin aynı denemede tek bir sonucu olabilir.
        builder.HasIndex(r => new { r.MockExamId, r.StudentId }).IsUnique().HasFilter(NotDeletedFilter);

        builder.OwnsMany(r => r.Subjects, subject =>
        {
            subject.ToTable("ExamResultSubjects", t =>
                t.HasCheckConstraint("CK_ExamResultSubjects_Counts", "[Correct] >= 0 AND [Wrong] >= 0 AND [Correct] + [Wrong] <= 40"));
            subject.WithOwner().HasForeignKey("ExamResultId");
            subject.Property<int>("Id");
            subject.HasKey("Id");
            subject.Property(s => s.Subject).HasConversion<string>().HasMaxLength(30).IsRequired();
            subject.Ignore(s => s.Net);
            subject.HasIndex("ExamResultId", nameof(SubjectResult.Subject)).IsUnique();
        });
    }
}
