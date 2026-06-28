using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Infrastructure.Persistence.Configurations;

internal sealed class ExternalDocumentConfiguration : IEntityTypeConfiguration<ExternalDocument>
{
    public void Configure(EntityTypeBuilder<ExternalDocument> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ExternalId)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(x => x.OrderNumber)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(x => x.DocumentType)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(x => x.DocumentNumber)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(x => x.Amount)
            .HasPrecision(18, 4)
            .IsRequired();

        builder.Property(x => x.Currency)
            .HasMaxLength(8)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.HasIndex(x => x.ExternalId)
            .IsUnique();

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "CK_ExternalDocuments_Status",
                "Status IN ('Created', 'Sent', 'Signed', 'Rejected', 'Cancelled')");

            t.HasCheckConstraint(
                "CK_ExternalDocuments_DocumentType",
                "DocumentType IN ('Invoice', 'ActOfWork')");
        });
    }
}
