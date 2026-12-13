using System.Text.Json;
using A98M.Domain.Blog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage;

namespace A98M.Infrastructure.Blog;

public sealed class BlogContext(DbContextOptions<BlogContext> options) : DbContext(options)
{
    public DbSet<BlogArticle> Articles => Set<BlogArticle>();
    public DbSet<BlogArticleViews> ArticleViews => Set<BlogArticleViews>();
    public DbSet<BlogCategory> Categories => Set<BlogCategory>();
    public DbSet<BlogTag> Tags => Set<BlogTag>();
    public DbSet<BlogArticleTag> ArticleTags => Set<BlogArticleTag>();
    public DbSet<BlogLanding> Landings => Set<BlogLanding>();
    public DbSet<BlogUrl> Urls => Set<BlogUrl>();
    public DbSet<BlogMedia> Media => Set<BlogMedia>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema("blog");
        model.Entity<BlogArticle>(article =>
        {
            article.ToTable("Articles");
            Locale(article.Property(x => x.Culture));
            Slug(article.Property(x => x.Slug));
            article.Property(x => x.Title).HasMaxLength(220);
            article.Property(x => x.Summary).HasMaxLength(500);
            article.Property(x => x.Version).IsRowVersion();
            article.HasIndex(x => new { x.Culture, x.Slug }).IsUnique();
            article.HasIndex(x => new { x.Culture, x.Status, x.PublishAtUtc });
            article.HasIndex(x => new { x.Status, x.PublishAtUtc });
            article.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            article.HasMany(x => x.Tags).WithOne().HasForeignKey(x => x.ArticleId);
            article.HasOne(x => x.Metrics).WithOne().HasForeignKey<BlogArticleViews>(x => x.ArticleId);
            Seo(article.Property(x => x.Seo));
        });
        model.Entity<BlogArticleViews>(views =>
        {
            views.ToTable("ArticleViews", table => table.HasCheckConstraint("CK_ArticleViews_Count", "[Count] >= 0"));
            views.HasKey(x => x.ArticleId);
            views.HasIndex(x => x.Count);
        });

        model.Entity<BlogTerm>(term =>
        {
            term.UseTpcMappingStrategy();
            Locale(term.Property(x => x.Culture));
            Slug(term.Property(x => x.Slug));
            term.Property(x => x.Name).HasMaxLength(160);
            term.Property(x => x.Version).IsRowVersion();
            term.HasIndex(x => new { x.Culture, x.Slug }).IsUnique();
            Seo(term.Property(x => x.Seo));
        });
        model.Entity<BlogCategory>().ToTable("Categories");
        model.Entity<BlogTag>().ToTable("Tags");
        model.Entity<BlogArticleTag>(link =>
        {
            link.ToTable("ArticleTags");
            link.HasKey(x => new { x.ArticleId, x.TagId });
            link.HasOne(x => x.Tag).WithMany().HasForeignKey(x => x.TagId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<BlogLanding>(landing =>
        {
            landing.ToTable("Landings");
            Locale(landing.Property(x => x.Culture));
            landing.HasIndex(x => x.Culture).IsUnique();
            landing.Property(x => x.Version).IsRowVersion();
            Seo(landing.Property(x => x.Seo));
        });
        model.Entity<BlogUrl>(url =>
        {
            url.ToTable("Urls");
            url.HasKey(x => new { x.Culture, x.Kind, x.Slug });
            url.HasIndex(x => new { x.Kind, x.TargetId });
            Locale(url.Property(x => x.Culture));
            Slug(url.Property(x => x.Slug));
        });
        model.Entity<BlogMedia>(media =>
        {
            media.ToTable("Media");
            media.Property(x => x.Alt).HasMaxLength(250);
            media.Property(x => x.Caption).HasMaxLength(500);
            media.HasIndex(x => x.OwnerId);
            media.HasIndex(x => x.EditToken);
            media.OwnsMany(x => x.Variants, variant =>
            {
                variant.ToTable("MediaVariants");
                variant.WithOwner().HasForeignKey("MediaId");
                variant.HasKey("MediaId", nameof(BlogMediaVariant.Width));
                variant.Property(x => x.Width).ValueGeneratedNever();
                variant.Property(x => x.FileKey).HasMaxLength(32).IsUnicode(false);
            });
        });
    }

    private static void Locale(PropertyBuilder<string> property) => property.HasMaxLength(2).IsUnicode(false);
    private static void Slug(PropertyBuilder<string> property) =>
        property.HasMaxLength(160).UseCollation("Latin1_General_100_BIN2");

    private static void Seo(PropertyBuilder<BlogSeo> property) =>
        property.HasConversion(value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
            value => JsonSerializer.Deserialize<BlogSeo>(value, (JsonSerializerOptions?)null)!);

    internal async Task<IDbContextTransaction> AcquireWriteAsync(CancellationToken ct)
    {
        var transaction = await Database.BeginTransactionAsync(ct);
        try
        {
            await using var command = Database.GetDbConnection().CreateCommand();
            command.Transaction = transaction.GetDbTransaction();
            command.CommandText = """
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = N'A98M.Blog.Write',
                    @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000;
                SELECT @result;
                """;
            if (await command.ExecuteScalarAsync(ct) is not int code || code < 0)
                throw new InvalidOperationException("The blog write lock could not be acquired.");
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }
}
