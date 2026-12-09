using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryManagement.Api.Features.BookCopies;

/// <summary>
/// EF-конфігурація сутності BookCopy. Обмеження з ERD:
/// InventoryNumber — унікальний серед усіх екземплярів (UK без фільтра),
/// формат INV-000123 (10 символів); Location — до 50 символів;
/// Condition — enum, що зберігається рядком.
/// </summary>
public sealed class BookCopyConfiguration : IEntityTypeConfiguration<BookCopy>
{
    public void Configure(EntityTypeBuilder<BookCopy> builder)
    {
        builder.ToTable("BookCopies", t =>
            t.HasCheckConstraint(
                "CK_BookCopies_InventoryNumber_Format",
                "\"InventoryNumber\" ~ '^INV-[0-9]{6}$'"));

        builder.HasKey(c => c.Id);

        builder.Property(c => c.InventoryNumber)
            .IsRequired()
            .HasMaxLength(10);

        builder.HasIndex(c => c.InventoryNumber)
            .IsUnique();

        builder.Property(c => c.Condition)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(c => c.Location)
            .IsRequired()
            .HasMaxLength(50);
    }
}
