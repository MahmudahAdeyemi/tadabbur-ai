using Domain.Reflections;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class ReflectionConfiguration : IEntityTypeConfiguration<Reflection>
{
    public void Configure(EntityTypeBuilder<Reflection> builder)
    {
        builder.ToTable("Reflections");
        builder.HasKey(r => r.Id);

        // Journal is listed newest first per user.
        builder.HasIndex(r => new { r.UserId, r.CreatedAt });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(r => r.StartVerseKey).HasMaxLength(8).IsRequired();
        builder.Property(r => r.EndVerseKey).HasMaxLength(8).IsRequired();
        builder.Property(r => r.Prompt).HasMaxLength(Reflection.MaxPromptLength);
        builder.Property(r => r.Text).HasMaxLength(Reflection.MaxTextLength).IsRequired();
    }
}
