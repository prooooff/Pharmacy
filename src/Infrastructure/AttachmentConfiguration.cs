using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharmacy.Domain;

namespace Pharmacy.Infrastructure;

internal sealed class AttachmentConfiguration : IEntityTypeConfiguration<Attachment>
{
    public void Configure(EntityTypeBuilder<Attachment> builder)
    {
        builder.ToTable("attachments");
        builder.HasKey(attachment => attachment.Id).HasName("pk_attachments");
        builder.Property(attachment => attachment.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(attachment => attachment.OriginalName).HasColumnName("original_name").HasMaxLength(255).IsRequired();
        builder.Property(attachment => attachment.MedicineId).HasColumnName("medicine_id");
        builder.HasIndex(attachment => attachment.MedicineId).HasDatabaseName("ix_attachments_medicine_id");
        builder.HasOne<Medicine>().WithMany()
            .HasForeignKey(attachment => attachment.MedicineId).OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_attachments_medicines");
    }
}
