using MeyAkademi.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeyAkademi.Persistence.Configurations;

public class InstructorConfiguration : BaseEntityConfiguration<Instructor>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Instructor> builder)
    {
        builder.ToTable("Instructors");

        builder.Property(i => i.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(i => i.LastName).HasMaxLength(100).IsRequired();
        builder.Property(i => i.Email).HasMaxLength(256).IsRequired();
        builder.Property(i => i.PhoneNumber).HasMaxLength(30);
        builder.Property(i => i.Title).HasMaxLength(50);
        builder.Ignore(i => i.FullName);

        builder.HasIndex(i => i.Email).IsUnique().HasFilter(NotDeletedFilter);

        builder.HasOne(i => i.Department)
            .WithMany(d => d.Instructors)
            .HasForeignKey(i => i.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
