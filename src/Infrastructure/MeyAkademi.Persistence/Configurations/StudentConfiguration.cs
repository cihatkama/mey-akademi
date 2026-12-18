using MeyAkademi.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeyAkademi.Persistence.Configurations;

public class StudentConfiguration : BaseEntityConfiguration<Student>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("Students");

        builder.Property(s => s.StudentNumber).HasMaxLength(20).IsRequired();
        builder.Property(s => s.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(s => s.LastName).HasMaxLength(100).IsRequired();
        builder.Property(s => s.Email).HasMaxLength(256).IsRequired();
        builder.Property(s => s.PhoneNumber).HasMaxLength(30);
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(s => s.Section).HasMaxLength(10);
        builder.Property(s => s.Field).HasConversion<string>().HasMaxLength(20);
        builder.Property(s => s.ParentName).HasMaxLength(200);
        builder.Property(s => s.ParentPhone).HasMaxLength(30);
        builder.Ignore(s => s.FullName);
        builder.Ignore(s => s.ClassName);

        builder.HasIndex(s => s.StudentNumber).IsUnique().HasFilter(NotDeletedFilter);
        builder.HasIndex(s => s.Email).IsUnique().HasFilter(NotDeletedFilter);
    }
}
