using MeyAkademi.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeyAkademi.Persistence.Configurations;

public class MockExamConfiguration : BaseEntityConfiguration<MockExam>
{
    protected override void ConfigureEntity(EntityTypeBuilder<MockExam> builder)
    {
        builder.ToTable("MockExams");

        builder.Property(e => e.Name).HasMaxLength(150).IsRequired();
        builder.Property(e => e.Type).HasConversion<string>().HasMaxLength(10).IsRequired();
        builder.Property(e => e.Publisher).HasMaxLength(150);

        builder.HasIndex(e => e.ExamDate);
    }
}
