using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharmacy.Domain;

namespace Pharmacy.Infrastructure;

internal sealed class MedicineCategoryConfiguration : IEntityTypeConfiguration<MedicineCategory>
{
    public void Configure(EntityTypeBuilder<MedicineCategory> builder)
    {
        builder.ToTable("medicine_categories");
        builder.HasKey(link => new { link.MedicineId, link.CategoryId }).HasName("pk_medicine_categories");
        builder.Property(link => link.MedicineId).HasColumnName("medicine_id");
        builder.Property(link => link.CategoryId).HasColumnName("category_id");
        builder.HasIndex(link => link.CategoryId).HasDatabaseName("ix_medicine_categories_category_id");
        builder.HasOne<Medicine>().WithMany(medicine => medicine.CategoryLinks)
            .HasForeignKey(link => link.MedicineId).OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_medicine_categories_medicines");
        builder.HasOne(link => link.Category).WithMany()
            .HasForeignKey(link => link.CategoryId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_medicine_categories_categories");
    }
}
