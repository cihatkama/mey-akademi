using MeyAkademi.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeyAkademi.Persistence.Configurations;

public class EnrollmentConfiguration : BaseEntityConfiguration<Enrollment>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Enrollment> builder)
    {
        builder.ToTable("Enrollments", t =>
            t.HasCheckConstraint("CK_Enrollments_Grade", "[Grade] IS NULL OR ([Grade] >= 0 AND [Grade] <= 100)"));

        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(e => e.Grade).HasPrecision(5, 2);

        // Bir öğrenci aynı derse yalnızca bir (silinmemiş) kayıtla bağlı olabilir.
        builder.HasIndex(e => new { e.StudentId, e.CourseId }).IsUnique().HasFilter(NotDeletedFilter);
        builder.HasIndex(e => e.CourseId);

        builder.HasOne(e => e.Student)
            .WithMany(s => s.Enrollments)
            .HasForeignKey(e => e.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Course)
            .WithMany(c => c.Enrollments)
            .HasForeignKey(e => e.CourseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
