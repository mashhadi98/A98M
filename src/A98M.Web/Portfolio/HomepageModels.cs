using A98M.Application.Blog;
using A98M.Application.Caching;
using A98M.Application.Portfolio;
using A98M.Web.Contact;

namespace A98M.Web.Portfolio;

public sealed class HomepageModels(IContentCache cache, IBlogPublicData blog)
{
    public Task<HomepageResult> ReadAsync(string culture, CancellationToken ct) =>
        cache.GetOrCreateAsync<HomepageQuery, HomepageResult>(new(culture), ct);

    public async Task<HomepageViewModel> BuildAsync(HomepageResult homepage, ContactForm form, CancellationToken ct)
    {
        var ids = homepage.FeaturedArticles.Items.Select(article => article.Id).ToArray();
        return new(homepage, await blog.ReadViewsAsync(ids, ct), form);
    }
}
