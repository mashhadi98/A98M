using System.Net.Mail;
using A98M.Application.Contact;
using A98M.Domain.Portfolio;

namespace A98M.Web.Contact;

public sealed class ContactForms(ContactCaptcha captcha, IConfiguration configuration)
{
    public ContactForm Create(HttpContext context, string culture, bool onHome, ContactInput? input = null,
        string? challengeId = null, IReadOnlyDictionary<string, ContactInputError>? errors = null,
        string? notice = null, bool useLocal = false, bool issueChallenge = true, bool submitted = false)
    {
        context.Response.Headers.CacheControl = "no-store";
        return new(culture, onHome, input ?? new(), captcha.Prepare(context, culture, challengeId, useLocal, issueChallenge),
            errors ?? new Dictionary<string, ContactInputError>(), Notice: notice, Submitted: submitted);
    }

    public ContactForm Success(HttpContext context, string culture, bool onHome, HomepageContact? copy = null)
    {
        context.Response.Headers.CacheControl = "no-store";
        var text = copy?.SuccessMessage ?? (culture == "fa"
            ? "از پیام شما متشکرم."
            : "Thank you for your message.");
        return new(culture, onHome, new(), new(false), new Dictionary<string, ContactInputError>(),
            Success: text, Submitted: true);
    }

    public IReadOnlyList<ContactLink> Links(string culture)
    {
        var links = new List<ContactLink>();
        foreach (var (key, label, icon) in new[] {
                     ("GithubUrl", "GitHub", "github"), ("LinkedInUrl", "LinkedIn", "linkedin"),
                     ("TelegramUrl", "Telegram", "send")
                 })
        {
            if (Uri.TryCreate(configuration[$"ContactSettings:{key}"], UriKind.Absolute, out var url) &&
                url.Scheme is "http" or "https")
                links.Add(new(label, url.AbsoluteUri, icon));
        }
        var email = configuration["ContactSettings:Email"];
        if (MailAddress.TryCreate(email, out var address) && address.Address == email)
            links.Add(new(culture == "fa" ? "ایمیل" : "Email", "mailto:" + address.Address, "mail"));
        return links;
    }
}
