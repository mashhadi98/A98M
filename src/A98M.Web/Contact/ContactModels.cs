using A98M.Application.Contact;

namespace A98M.Web.Contact;

public sealed record ContactPost : ContactInput
{
    public string? Surface { get; init; }
    public string? Intent { get; init; }
    public string? CaptchaId { get; init; }
    public string? CaptchaAnswer { get; init; }
}

public sealed record ContactChallenge(bool Local, string? SiteKey = null, string? Id = null);

public sealed record ContactForm(string Culture, bool OnHome, ContactInput Input, ContactChallenge Challenge,
    IReadOnlyDictionary<string, ContactInputError> Errors, string? Notice = null,
    string? Success = null, bool Submitted = false)
{
    public string Local(string fa, string en) => Culture == "fa" ? fa : en;
    public string Prefix => OnHome ? "home-contact" : "page-contact";

    public string? Error(string field, int limit) => Errors.TryGetValue(field, out var error)
        ? error switch
        {
            ContactInputError.Required => Local("این فیلد الزامی است.", "This field is required."),
            ContactInputError.Email => Local("یک نشانی ایمیل معتبر وارد کنید.", "Enter a valid email address."),
            _ => Local($"حداکثر {limit} کاراکتر وارد کنید.", $"Enter at most {limit} characters.")
        }
        : null;
}

public sealed record ContactLink(string Label, string Url, string Icon);
public sealed record ContactPage(ContactForm Form, IReadOnlyList<ContactLink> Links);
