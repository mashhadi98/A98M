using System.Net.Mail;
using A98M.Application.Technical;
using A98M.Domain.Contact;

namespace A98M.Application.Contact;

public record ContactInput
{
    public string? FullName { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? Subject { get; init; }
    public string? Message { get; init; }
}

public enum ContactInputError { Required, TooLong, Email }

public sealed record ContactSubmissionResult(IReadOnlyDictionary<string, ContactInputError> Errors,
    CaptchaVerification? Captcha = null);

public sealed class ContactSubmission(IContactMessages messages, TimeProvider timeProvider)
{
    public async Task<ContactSubmissionResult> SubmitAsync(string culture, ContactInput input,
        Func<CancellationToken, Task<CaptchaVerification>> verifyCaptcha, CancellationToken ct)
    {
        if (!ContentRoutes.IsCulture(culture))
            throw new ArgumentOutOfRangeException(nameof(culture));

        var errors = new Dictionary<string, ContactInputError>();
        var name = Field(input.FullName, nameof(input.FullName), ContactMessage.NameLimit);
        var email = Field(input.Email, nameof(input.Email), ContactMessage.EmailLimit);
        var phone = Field(input.Phone, nameof(input.Phone), ContactMessage.PhoneLimit, required: false);
        var subject = Field(input.Subject, nameof(input.Subject), ContactMessage.SubjectLimit);
        var message = Field(input.Message, nameof(input.Message), ContactMessage.MessageLimit);

        if (!errors.ContainsKey(nameof(input.Email)) &&
            (!MailAddress.TryCreate(email, out var address) || address.Address != email || address.DisplayName.Length != 0))
            errors.Add(nameof(input.Email), ContactInputError.Email);
        if (errors.Count != 0)
            return new(errors);

        var captcha = await verifyCaptcha(ct);
        if (captcha == CaptchaVerification.Valid)
        {
            await messages.AddAsync(new ContactMessage
            {
                Id = Guid.NewGuid(), Language = culture, CreatedAtUtc = timeProvider.GetUtcNow(),
                FullName = name, Email = email, Phone = phone.Length == 0 ? null : phone,
                Subject = subject, Message = message
            }, ct);
        }
        return new(errors, captcha);

        string Field(string? raw, string key, int limit, bool required = true)
        {
            var value = raw?.Trim() ?? "";
            if (required && value.Length == 0)
                errors.Add(key, ContactInputError.Required);
            else if (value.Length > limit)
                errors.Add(key, ContactInputError.TooLong);
            return value;
        }
    }
}
