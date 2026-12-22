using MeyAkademi.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeyAkademi.Persistence.Configurations;

public abstract class BaseEntityConfiguration<T> : IEntityTypeConfiguration<T> where T : BaseEntity
{
    /// <summary>Yumuşak silinmiş kayıtları benzersiz indekslerin dışında bırakan filtre.</summary>
    protected const string NotDeletedFilter = "[IsDeleted] = 0";

    public void Configure(EntityTypeBuilder<T> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.CreatedAtUtc).IsRequired();
        builder.Property(e => e.IsDeleted).HasDefaultValue(false);
        // Yumuşak silme sorgu filtresi ApplicationDbContext içinde tüm varlıklara merkezi olarak uygulanır.

        ConfigureEntity(builder);
    }

    protected abstract void ConfigureEntity(EntityTypeBuilder<T> builder);
}
