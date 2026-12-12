using Domain.Bookmarks;
using Domain.Memorisation;
using Domain.Reading;
using Domain.Reflections;
using Domain.Revision;
using Infrastructure.Identity;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

/// <summary>
/// The app's database. Identity tables (users, logins...) come from IdentityDbContext;
/// our own tables (reading plans, reflections...) will be added here as DbSets.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options), IDataProtectionKeyContext
{
    /// <summary>Keys that protect login tokens. Kept in the database so logins survive restarts and redeploys.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<ReadingPlan> ReadingPlans => Set<ReadingPlan>();
    public DbSet<Reflection> Reflections => Set<Reflection>();
    public DbSet<MemorisationEntry> MemorisationEntries => Set<MemorisationEntry>();
    public DbSet<HifzProfile> HifzProfiles => Set<HifzProfile>();
    public DbSet<RevisionPage> RevisionPages => Set<RevisionPage>();
    public DbSet<Bookmark> Bookmarks => Set<Bookmark>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Picks up every IEntityTypeConfiguration in this project.
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
