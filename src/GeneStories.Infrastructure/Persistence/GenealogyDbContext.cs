using GeneStories.Domain;
using Microsoft.EntityFrameworkCore;

namespace GeneStories.Infrastructure.Persistence;

public class GenealogyDbContext : DbContext
{
    public GenealogyDbContext(DbContextOptions<GenealogyDbContext> options)
        : base(options)
    {
    }

    public DbSet<Person> People => Set<Person>();
    public DbSet<Family> Families => Set<Family>();
    public DbSet<FamilyChild> FamilyChildren => Set<FamilyChild>();
    public DbSet<Place> Places => Set<Place>();
    public DbSet<MediaItem> MediaItems => Set<MediaItem>();
    public DbSet<MediaAttachment> MediaAttachments => Set<MediaAttachment>();
    public DbSet<MediaTag> MediaTags => Set<MediaTag>();
    public DbSet<Website> Websites => Set<Website>();
    public DbSet<WebsiteAttachment> WebsiteAttachments => Set<WebsiteAttachment>();
    public DbSet<FactType> FactTypes => Set<FactType>();
    public DbSet<GenealogyEvent> Events => Set<GenealogyEvent>();
    public DbSet<ArchiveInfo> ArchiveInfo => Set<ArchiveInfo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Person>(entity =>
        {
            entity.Property(p => p.GivenName).HasMaxLength(120);
            entity.Property(p => p.Surname).HasMaxLength(160);
            entity.Property(p => p.Nickname).HasMaxLength(120);
            entity.Property(p => p.BirthDate).HasMaxLength(80);
            entity.Property(p => p.DeathDate).HasMaxLength(80);
            entity.HasIndex(p => p.Surname);
            entity.HasIndex(p => p.GivenName);

            entity.HasOne(p => p.BirthPlace)
                .WithMany()
                .HasForeignKey(p => p.BirthPlaceId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(p => p.DeathPlace)
                .WithMany()
                .HasForeignKey(p => p.DeathPlaceId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Family>(entity =>
        {
            entity.Property(f => f.MarriageDate).HasMaxLength(80);

            entity.HasOne(f => f.Partner1)
                .WithMany(p => p.FamiliesAsPartner1)
                .HasForeignKey(f => f.Partner1Id)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(f => f.Partner2)
                .WithMany(p => p.FamiliesAsPartner2)
                .HasForeignKey(f => f.Partner2Id)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(f => f.MarriagePlace)
                .WithMany()
                .HasForeignKey(f => f.MarriagePlaceId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<FamilyChild>(entity =>
        {
            entity.HasOne(fc => fc.Family)
                .WithMany(f => f.Children)
                .HasForeignKey(fc => fc.FamilyId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(fc => fc.Child)
                .WithMany(p => p.ChildLinks)
                .HasForeignKey(fc => fc.ChildId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(fc => new { fc.FamilyId, fc.ChildId }).IsUnique();
            entity.HasIndex(fc => new { fc.FamilyId, fc.SortOrder });
        });

        modelBuilder.Entity<Place>(entity =>
        {
            entity.Property(p => p.Name).HasMaxLength(200);
            entity.HasIndex(p => p.Name);
            entity.HasOne(p => p.OwnerPlace)
                .WithMany(p => p.Details)
                .HasForeignKey(p => p.OwnerPlaceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MediaItem>(entity =>
        {
            entity.Property(m => m.Title).HasMaxLength(240);
            entity.Property(m => m.FilePath).HasMaxLength(1024);
            entity.Property(m => m.DateText).HasMaxLength(200);
            entity.HasMany(m => m.Attachments)
                .WithOne(a => a.MediaItem)
                .HasForeignKey(a => a.MediaItemId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(m => m.Tags)
                .WithOne(t => t.MediaItem)
                .HasForeignKey(t => t.MediaItemId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MediaAttachment>(entity =>
        {
            entity.Property(a => a.LinkType).HasConversion<int>();
            entity.HasIndex(a => new { a.MediaItemId, a.LinkType, a.TargetId }).IsUnique();
        });

        modelBuilder.Entity<Website>(entity =>
        {
            entity.Property(website => website.Url).HasMaxLength(2048);
            entity.Property(website => website.Name).HasMaxLength(300);
            entity.Property(website => website.PostDate).HasMaxLength(100);
            entity.HasOne(website => website.OwnerSite)
                .WithMany(website => website.SubPages)
                .HasForeignKey(website => website.OwnerSiteId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasMany(website => website.Attachments)
                .WithOne(attachment => attachment.Website)
                .HasForeignKey(attachment => attachment.WebsiteId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<WebsiteAttachment>(entity =>
        {
            entity.Property(attachment => attachment.LinkType).HasConversion<int>();
            entity.HasIndex(attachment => new { attachment.WebsiteId, attachment.LinkType, attachment.TargetId }).IsUnique();
        });

        modelBuilder.Entity<MediaTag>(entity =>
        {
            entity.Property(t => t.Name).HasMaxLength(80);
            entity.HasIndex(t => new { t.MediaItemId, t.Name }).IsUnique();
        });

        modelBuilder.Entity<FactType>(entity =>
        {
            entity.Property(f => f.Name).HasMaxLength(120);
            entity.Property(f => f.Abbreviation).HasMaxLength(20);
            entity.Property(f => f.GedcomTag).HasMaxLength(20);
            entity.Property(f => f.Sentence).HasMaxLength(500);
            entity.Property(f => f.IsBuiltIn).HasDefaultValue(false);
            entity.HasIndex(f => new { f.RecordType, f.Name });
        });

        modelBuilder.Entity<GenealogyEvent>(entity =>
        {
            entity.Property(e => e.Date).HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.Sentence).HasMaxLength(2000);

            entity.HasOne(e => e.EventType)
                .WithMany(factType => factType.Events)
                .HasForeignKey(e => e.EventTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Place)
                .WithMany()
                .HasForeignKey(e => e.PlaceId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.PlaceDetail)
                .WithMany()
                .HasForeignKey(e => e.PlaceDetailId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(e => e.EventTypeId);
            entity.HasIndex(e => new { e.OwnerType, e.OwnerId });
            entity.HasIndex(e => e.PlaceId);
            entity.HasIndex(e => e.PlaceDetailId);
        });

        modelBuilder.Entity<ArchiveInfo>(entity =>
        {
            entity.Property(a => a.Name).HasMaxLength(200);
        });
    }
}
