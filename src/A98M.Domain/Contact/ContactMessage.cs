namespace A98M.Domain.Contact;

public sealed class ContactMessage
{
    public const int NameLimit = 120;
    public const int EmailLimit = 254;
    public const int PhoneLimit = 40;
    public const int SubjectLimit = 200;
    public const int MessageLimit = 5000;

    public Guid Id { get; init; }
    public string FullName { get; init; } = "";
    public string Email { get; init; } = "";
    public string? Phone { get; init; }
    public string Subject { get; init; } = "";
    public string Message { get; init; } = "";
    public string Language { get; init; } = "";
    public bool IsRead { get; set; }
    public DateTimeOffset CreatedAtUtc { get; init; }
}
