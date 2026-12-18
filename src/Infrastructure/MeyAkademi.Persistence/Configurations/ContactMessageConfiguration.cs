using MeyAkademi.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeyAkademi.Persistence.Configurations;

public class ContactMessageConfiguration : IEntityTypeConfiguration<ContactMessage>
{
    public void Configure(EntityTypeBuilder<ContactMessage> builder)
    {
        builder.ToTable("ContactMessages");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.FullName).HasMaxLength(ContactMessage.FullNameMaxLength).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(ContactMessage.EmailMaxLength).IsRequired();
        builder.Property(x => x.Subject).HasMaxLength(ContactMessage.SubjectMaxLength).IsRequired();
        builder.Property(x => x.Message).HasMaxLength(ContactMessage.MessageMaxLength).IsRequired();
        builder.Property(x => x.IsRead).HasDefaultValue(false);

        builder.HasIndex(x => x.CreatedAtUtc);
    }
}
