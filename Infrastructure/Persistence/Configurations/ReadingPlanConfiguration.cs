using Domain.Reading;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class ReadingPlanConfiguration : IEntityTypeConfiguration<ReadingPlan>
{
    public void Configure(EntityTypeBuilder<ReadingPlan> builder)
    {
        builder.ToTable("ReadingPlans");
        builder.HasKey(p => p.Id);

        // One plan per user; deleting the user deletes their plan.
        builder.HasIndex(p => p.UserId).IsUnique();
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(p => p.Goal).HasConversion<string>().HasMaxLength(32);
        builder.Property(p => p.DailyTime).HasConversion<string>().HasMaxLength(16);
    }
}
