using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharmacy.Domain;

namespace Pharmacy.Infrastructure;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    internal const string NameIndex = "ux_categories_name";

    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories");
        builder.HasKey(category => category.Id).HasName("pk_categories");
        builder.Property(category => category.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(category => category.Name).HasColumnName("name").HasMaxLength(255).IsRequired();
        builder.Property(category => category.CreatedAt).HasColumnName("created_at");
        builder.HasIndex(category => category.Name).HasDatabaseName(NameIndex).IsUnique();
    }
}
