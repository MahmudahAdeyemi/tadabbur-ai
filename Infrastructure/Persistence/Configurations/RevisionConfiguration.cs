using Domain.Bookmarks;
using Domain.Revision;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class HifzProfileConfiguration : IEntityTypeConfiguration<HifzProfile>
{
    public void Configure(EntityTypeBuilder<HifzProfile> builder)
    {
        builder.ToTable("HifzProfiles");
        builder.HasKey(p => p.UserId); // one profile per user
        builder.Ignore(p => p.PagesPerDay);
        builder.Ignore(p => p.NewVersesPerDay);
        builder.HasOne<ApplicationUser>().WithOne().HasForeignKey<HifzProfile>(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class RevisionPageConfiguration : IEntityTypeConfiguration<RevisionPage>
{
    public void Configure(EntityTypeBuilder<RevisionPage> builder)
    {
        builder.ToTable("RevisionPages");
        builder.HasKey(p => p.Id);

        // One row per user per mushaf page; the daily queue reads a user's due pages.
        builder.HasIndex(p => new { p.UserId, p.Page }).IsUnique();
        builder.HasIndex(p => new { p.UserId, p.DueOn });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(p => p.LastRating).HasConversion<string>().HasMaxLength(16);
    }
}

public sealed class BookmarkConfiguration : IEntityTypeConfiguration<Bookmark>
{
    public void Configure(EntityTypeBuilder<Bookmark> builder)
    {
        builder.ToTable("Bookmarks");
        builder.HasKey(b => b.Id);
        builder.Ignore(b => b.Key);

        builder.HasIndex(b => new { b.UserId, b.Surah, b.Verse }).IsUnique();
        builder.HasIndex(b => new { b.UserId, b.CreatedAt });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(b => b.UserId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(b => b.Note).HasMaxLength(Bookmark.MaxNoteLength);
    }
}
