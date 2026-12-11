using System.Reflection;
using ArtGallery.Application.Contracts;
using ArtGallery.Domain.Common;
using ArtGallery.Domain.Entities;
using ArtGallery.Persistence.SeedData;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace ArtGallery.Persistence.Context;

public class ArtGalleryDbContext : DbContext
{
    private readonly ILoggedInUserService _loggedInUserService;
    private readonly TimeProvider _timeProvider;

    public DbSet<Artist> Artists => Set<Artist>();
    public DbSet<Painting> Paintings => Set<Painting>();
    public DbSet<Biography> Biographies => Set<Biography>();
    public DbSet<Exhibition> Exhibitions => Set<Exhibition>();
    public DbSet<Genre> Genres => Set<Genre>();
    public DbSet<Museum> Museums => Set<Museum>();
    public DbSet<City> Cities => Set<City>();
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<PaintingTag> PaintingTags => Set<PaintingTag>();
    public DbSet<PaintingExhibition> PaintingExhibitions => Set<PaintingExhibition>();
    public DbSet<ArtistImage> ArtistImages => Set<ArtistImage>();
    public DbSet<PaintingImage> PaintingImages => Set<PaintingImage>();

    public ArtGalleryDbContext(DbContextOptions<ArtGalleryDbContext> options,
        ILoggedInUserService loggedInUserService,
        TimeProvider timeProvider)
        : base(options)
    {
        _loggedInUserService = loggedInUserService;
        _timeProvider = timeProvider;

        // Cascades run at SaveChanges, after a soft delete has turned the DELETE into an UPDATE, so
        // removing an artist or painting never cascades a physical delete to its images or links.
        ChangeTracker.CascadeDeleteTiming = CascadeTiming.OnSaveChanges;
        ChangeTracker.DeleteOrphansTiming = CascadeTiming.OnSaveChanges;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Ignore<ApplicationUser>();
        modelBuilder.Ignore<AppRole>();
        modelBuilder.Ignore<AppUserRole>();

        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        SeedDataInitializer.ContextSeed(modelBuilder);

        ConfigureSoftDeleteFilters(modelBuilder);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        PrepareChanges();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        PrepareChanges();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>
    /// Soft-deleted entities are hidden, and so are the rows that only make sense with them (images,
    /// biography, painting links and favorites), so nothing points at a deleted entity. The links
    /// themselves are still removed physically when they are deleted on their own: their composite keys
    /// would otherwise block adding the same link again.
    /// </summary>
    private static void ConfigureSoftDeleteFilters(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Artist>().HasQueryFilter(a => !a.IsDeleted);
        modelBuilder.Entity<Painting>().HasQueryFilter(p => !p.IsDeleted);
        modelBuilder.Entity<Exhibition>().HasQueryFilter(e => !e.IsDeleted);
        modelBuilder.Entity<Tag>().HasQueryFilter(t => !t.IsDeleted);

        modelBuilder.Entity<Biography>().HasQueryFilter(b => !b.Artist.IsDeleted);
        modelBuilder.Entity<ArtistImage>().HasQueryFilter(i => !i.Artist.IsDeleted);
        modelBuilder.Entity<PaintingImage>().HasQueryFilter(i => !i.Painting.IsDeleted);
        modelBuilder.Entity<PaintingTag>().HasQueryFilter(pt => !pt.Painting.IsDeleted && !pt.Tag.IsDeleted);
        modelBuilder.Entity<PaintingExhibition>()
            .HasQueryFilter(pe => !pe.Painting.IsDeleted && !pe.Exhibition.IsDeleted);
        modelBuilder.Entity<UserFavoritePainting>().HasQueryFilter(f => !f.Painting.IsDeleted);
        modelBuilder.Entity<UserFavoriteArtist>().HasQueryFilter(f => !f.Artist.IsDeleted);
    }

    private void PrepareChanges()
    {
        // A soft-deletable entity is marked instead of removed. Unchanged + IsDeleted = true becomes an
        // UPDATE of that column (and the audit columns below) when the changes are detected.
        foreach (var entry in ChangeTracker.Entries<ISoftDeletable>()
                     .Where(entry => entry.State == EntityState.Deleted)
                     .ToList())
        {
            entry.State = EntityState.Unchanged;
            entry.Entity.IsDeleted = true;
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedDate = now;
                    entry.Entity.CreatedBy = _loggedInUserService.UserId;
                    break;
                case EntityState.Modified:
                    entry.Entity.LastModifiedDate = now;
                    entry.Entity.LastModifiedBy = _loggedInUserService.UserId;
                    break;
            }
        }
    }
}
