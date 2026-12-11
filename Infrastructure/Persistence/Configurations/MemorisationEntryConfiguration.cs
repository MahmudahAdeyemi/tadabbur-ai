using Domain.Memorisation;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class MemorisationEntryConfiguration : IEntityTypeConfiguration<MemorisationEntry>
{
    public void Configure(EntityTypeBuilder<MemorisationEntry> builder)
    {
        builder.ToTable("MemorisationEntries");
        builder.HasKey(e => e.Id);
        builder.Ignore(e => e.Key);

        // One row per user per verse; "continue where you stopped" reads the latest.
        builder.HasIndex(e => new { e.UserId, e.Surah, e.Verse }).IsUnique();
        builder.HasIndex(e => new { e.UserId, e.UpdatedAt });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(16);
    }
}
