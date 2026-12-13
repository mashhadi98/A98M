using A98M.Domain.Projects;
using Microsoft.EntityFrameworkCore;

namespace A98M.Infrastructure.Projects;

public sealed class ProjectsContext(DbContextOptions<ProjectsContext> options) : DbContext(options)
{
    internal const string Schema = "projects";
    internal const string HistoryTable = "__ProjectsMigrationsHistory";

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Technology> Technologies => Set<Technology>();
    public DbSet<ProjectTechnology> ProjectTechnologies => Set<ProjectTechnology>();
    public DbSet<FeaturedProject> FeaturedProjects => Set<FeaturedProject>();
    public DbSet<ProjectCover> Covers => Set<ProjectCover>();
    public DbSet<ProjectUrl> Urls => Set<ProjectUrl>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        const string binaryCollation = "Latin1_General_100_BIN2";
        model.HasDefaultSchema(Schema);

        model.Entity<Project>(project =>
        {
            project.ToTable("Projects", table =>
            {
                table.HasCheckConstraint("CK_Projects_Language", "[Language] IN ('fa', 'en')");
                table.HasCheckConstraint("CK_Projects_SortOrder", "[SortOrder] >= 0");
            });
            project.Property(x => x.Language).HasMaxLength(2).IsUnicode(false).UseCollation(binaryCollation);
            project.Property(x => x.Slug).HasMaxLength(160).UseCollation(binaryCollation);
            project.Property(x => x.Title).HasMaxLength(220);
            project.Property(x => x.Summary).HasMaxLength(500);
            project.Property(x => x.CategoryLabel).HasMaxLength(160);
            project.Property(x => x.Role).HasMaxLength(160);
            project.Property(x => x.DemoUrl).HasMaxLength(2048);
            project.Property(x => x.GithubUrl).HasMaxLength(2048);
            project.Property(x => x.SeoTitle).HasMaxLength(220);
            project.Property(x => x.SeoDescription).HasMaxLength(500);
            project.Property(x => x.Version).IsRowVersion();
            project.HasAlternateKey(x => new { x.Language, x.Id });
            project.HasIndex(x => new { x.Language, x.Slug }).IsUnique();
            project.HasIndex(x => new { x.Language, x.SortOrder, x.Id });
        });

        model.Entity<Technology>(technology =>
        {
            technology.ToTable("Technologies");
            technology.Property(x => x.Name).HasMaxLength(120);
            technology.Property(x => x.NormalizedName).HasMaxLength(120).UseCollation(binaryCollation);
            technology.HasIndex(x => x.NormalizedName).IsUnique();
        });

        model.Entity<ProjectTechnology>(link =>
        {
            link.ToTable("ProjectTechnologies", table =>
                table.HasCheckConstraint("CK_ProjectTechnologies_Position", "[Position] > 0"));
            link.HasKey(x => new { x.ProjectId, x.TechnologyId });
            link.HasIndex(x => new { x.ProjectId, x.Position }).IsUnique();
            link.HasOne<Project>().WithMany(x => x.Technologies).HasForeignKey(x => x.ProjectId);
            link.HasOne(x => x.Technology).WithMany().HasForeignKey(x => x.TechnologyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<FeaturedProject>(featured =>
        {
            featured.ToTable("FeaturedProjects", table =>
                table.HasCheckConstraint("CK_FeaturedProjects_Position", "[Position] BETWEEN 1 AND 3"));
            featured.Property(x => x.Language).HasMaxLength(2).IsUnicode(false).UseCollation(binaryCollation);
            featured.HasKey(x => new { x.Language, x.ProjectId });
            featured.HasIndex(x => new { x.Language, x.Position }).IsUnique();
            featured.HasOne<Project>().WithMany().HasForeignKey(x => new { x.Language, x.ProjectId })
                .HasPrincipalKey(x => new { x.Language, x.Id });
        });

        model.Entity<ProjectCover>(cover =>
        {
            cover.ToTable("Covers");
            cover.Property(x => x.Alt).HasMaxLength(250);
            cover.HasOne<Project>().WithOne(x => x.Cover).HasForeignKey<ProjectCover>(x => x.ProjectId);
            cover.OwnsMany(x => x.Variants, variant =>
            {
                variant.ToTable("CoverVariants", table =>
                    table.HasCheckConstraint("CK_CoverVariants_Dimensions", "[Width] > 0 AND [Height] > 0"));
                variant.WithOwner().HasForeignKey("CoverId");
                variant.HasKey("CoverId", nameof(ProjectCoverVariant.Width));
                variant.Property(x => x.Width).ValueGeneratedNever();
                variant.Property(x => x.FileKey).HasMaxLength(32).IsUnicode(false);
                variant.HasIndex(x => x.FileKey).IsUnique();
            });
        });

        model.Entity<ProjectUrl>(url =>
        {
            url.ToTable("Urls", table =>
            {
                table.HasCheckConstraint("CK_ProjectUrls_Language", "[Language] IN ('fa', 'en')");
                table.HasCheckConstraint("CK_ProjectUrls_State", """
                    ([ProjectId] IS NOT NULL AND [DeletedAtUtc] IS NULL)
                    OR ([ProjectId] IS NULL AND [DeletedAtUtc] IS NOT NULL AND [IsCurrent] = 0)
                    """);
            });
            url.Property(x => x.Language).HasMaxLength(2).IsUnicode(false).UseCollation(binaryCollation);
            url.Property(x => x.Slug).HasMaxLength(160).UseCollation(binaryCollation);
            url.HasKey(x => new { x.Language, x.Slug });
            url.HasIndex(x => new { x.Language, x.ProjectId, x.IsCurrent }).IsUnique()
                .HasFilter("[IsCurrent] = 1");
            url.HasOne<Project>().WithMany().HasForeignKey(x => new { x.Language, x.ProjectId })
                .HasPrincipalKey(x => new { x.Language, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
