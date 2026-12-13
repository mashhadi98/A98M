using System.Text.Json;
using A98M.Domain.Portfolio;
using A98M.Infrastructure.Technical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage;

namespace A98M.Infrastructure.Portfolio;

public sealed class PortfolioContext(DbContextOptions<PortfolioContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Technology> Technologies => Set<Technology>();
    public DbSet<ProjectTechnology> ProjectTechnologies => Set<ProjectTechnology>();
    public DbSet<FeaturedProject> Featured => Set<FeaturedProject>();
    public DbSet<ProjectListing> Listings => Set<ProjectListing>();
    public DbSet<ProjectUrl> Urls => Set<ProjectUrl>();
    public DbSet<ProjectMedia> Media => Set<ProjectMedia>();
    public DbSet<WorkExperience> WorkExperiences => Set<WorkExperience>();
    public DbSet<ExperienceTechnology> ExperienceTechnologies => Set<ExperienceTechnology>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema("portfolio");
        model.Entity<Project>(project =>
        {
            project.ToTable("Projects");
            Locale(project.Property(x => x.Culture));
            Slug(project.Property(x => x.Slug));
            project.Property(x => x.Title).HasMaxLength(220);
            project.Property(x => x.Summary).HasMaxLength(500);
            project.Property(x => x.CategoryLabel).HasMaxLength(160);
            project.Property(x => x.Role).HasMaxLength(160);
            project.Property(x => x.DemoUrl).HasMaxLength(2048);
            project.Property(x => x.GithubUrl).HasMaxLength(2048);
            project.Property(x => x.Version).IsRowVersion();
            project.HasAlternateKey(x => new { x.Id, x.Culture });
            project.HasIndex(x => new { x.Culture, x.Slug }).IsUnique();
            project.HasIndex(x => new { x.Culture, x.SortOrder, x.Id });
            project.HasMany(x => x.Technologies).WithOne().HasForeignKey(x => x.ProjectId);
            Seo(project.Property(x => x.Seo));
        });

        model.Entity<Technology>(technology =>
        {
            technology.ToTable("Technologies");
            technology.Property(x => x.Name).HasMaxLength(100);
            technology.Property(x => x.NormalizedName).HasMaxLength(100).UseCollation("Latin1_General_100_BIN2");
            technology.HasIndex(x => x.NormalizedName).IsUnique();
        });
        model.Entity<ProjectTechnology>(link =>
        {
            link.ToTable("ProjectTechnologies");
            link.HasKey(x => new { x.ProjectId, x.TechnologyId });
            link.HasOne(x => x.Technology).WithMany().HasForeignKey(x => x.TechnologyId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<WorkExperience>(experience =>
        {
            experience.ToTable("WorkExperiences", table => table.HasCheckConstraint("CK_WorkExperiences_Range",
                "[EndMonth] IS NULL OR [EndMonth] >= [StartMonth]"));
            Locale(experience.Property(x => x.Culture));
            experience.Property(x => x.Company).HasMaxLength(160);
            experience.Property(x => x.Title).HasMaxLength(160);
            experience.Property(x => x.Summary).HasMaxLength(500);
            experience.Property(x => x.StartMonth).HasColumnType("date");
            experience.Property(x => x.EndMonth).HasColumnType("date");
            experience.Property(x => x.AnchorKey).HasMaxLength(47).IsUnicode(false);
            experience.Property(x => x.Version).IsRowVersion();
            experience.HasIndex(x => x.AnchorKey).IsUnique();
            experience.HasIndex(x => new { x.Culture, x.StartMonth, x.SortOrder, x.Id });
            experience.HasMany(x => x.Technologies).WithOne().HasForeignKey(x => x.ExperienceId);
        });
        model.Entity<ExperienceTechnology>(link =>
        {
            link.ToTable("ExperienceTechnologies");
            link.HasKey(x => new { x.ExperienceId, x.TechnologyId });
            link.HasOne(x => x.Technology).WithMany().HasForeignKey(x => x.TechnologyId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<FeaturedProject>(featured =>
        {
            featured.ToTable("FeaturedProjects", table =>
                table.HasCheckConstraint("CK_FeaturedProjects_Position", "[Position] BETWEEN 1 AND 3"));
            Locale(featured.Property(x => x.Culture));
            featured.HasKey(x => new { x.Culture, x.Position });
            featured.HasIndex(x => new { x.Culture, x.ProjectId }).IsUnique();
            featured.HasOne(x => x.Project).WithMany().HasForeignKey(x => new { x.ProjectId, x.Culture })
                .HasPrincipalKey(x => new { x.Id, x.Culture }).OnDelete(DeleteBehavior.Cascade);
        });
        model.Entity<ProjectListing>(listing =>
        {
            listing.ToTable("Listings");
            Locale(listing.Property(x => x.Culture));
            listing.HasIndex(x => x.Culture).IsUnique();
            listing.Property(x => x.Version).IsRowVersion();
            Seo(listing.Property(x => x.Seo));
        });
        model.Entity<ProjectUrl>(url =>
        {
            url.ToTable("Urls");
            Locale(url.Property(x => x.Culture));
            Slug(url.Property(x => x.Slug));
            url.HasKey(x => new { x.Culture, x.Slug });
            url.HasIndex(x => x.ProjectId);
        });
        model.Entity<ProjectMedia>(media =>
        {
            media.ToTable("Media");
            media.Property(x => x.Alt).HasMaxLength(250);
            media.Property(x => x.Caption).HasMaxLength(500);
            media.HasIndex(x => x.ProjectId);
            media.HasIndex(x => x.ListingId);
            media.HasIndex(x => x.EditToken);
            media.OwnsMany(x => x.Variants, variant =>
            {
                variant.ToTable("MediaVariants");
                variant.WithOwner().HasForeignKey("MediaId");
                variant.HasKey("MediaId", nameof(ProjectMediaVariant.Width));
                variant.Property(x => x.Width).ValueGeneratedNever();
                variant.Property(x => x.FileKey).HasMaxLength(32).IsUnicode(false);
            });
        });
    }

    private static void Locale(PropertyBuilder<string> property) => property.HasMaxLength(2).IsUnicode(false);
    private static void Slug(PropertyBuilder<string> property) =>
        property.HasMaxLength(160).UseCollation("Latin1_General_100_BIN2");

    private static void Seo(PropertyBuilder<ProjectSeo> property) =>
        property.HasConversion(value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
            value => JsonSerializer.Deserialize<ProjectSeo>(value, (JsonSerializerOptions?)null)!);

    internal Task<IDbContextTransaction> AcquireWriteAsync(CancellationToken ct) =>
        SqlWriteLock.AcquireAsync(this, "A98M.Portfolio.Write", ct);
}
