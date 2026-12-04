using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharmacy.Domain;

namespace Pharmacy.Infrastructure;

internal sealed class MedicineConfiguration : IEntityTypeConfiguration<Medicine>
{
    internal const string TitleIndex = "ux_medicines_title";

    public void Configure(EntityTypeBuilder<Medicine> builder)
    {
        builder.ToTable("medicines");
        builder.HasKey(medicine => medicine.Id).HasName("pk_medicines");
        builder.Property(medicine => medicine.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(medicine => medicine.Title).HasColumnName("title").HasMaxLength(255).IsRequired();
        builder.Property(medicine => medicine.Description).HasColumnName("description").HasMaxLength(500).IsRequired();
        builder.Property(medicine => medicine.CreatedAt).HasColumnName("created_at");
        builder.Property(medicine => medicine.UpdatedAt).HasColumnName("updated_at");
        builder.Property<uint>("Version").IsRowVersion().HasColumnName("xmin");
        builder.HasIndex(medicine => medicine.Title).HasDatabaseName(TitleIndex).IsUnique();
        builder.OwnsOne(medicine => medicine.Attributes, attributes =>
        {
            attributes.ToJson("attributes");
            attributes.Property(value => value.ReleaseForm).HasJsonPropertyName("release_form");
            attributes.Property(value => value.Dosage).HasJsonPropertyName("dosage");
            attributes.Property(value => value.Manufacturer).HasJsonPropertyName("manufacturer");
        });
        builder.Navigation(medicine => medicine.Attributes).IsRequired();
    }
}
