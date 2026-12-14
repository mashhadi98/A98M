using A98M.Domain.Contact;

namespace A98M.Application.Contact;

public sealed record ContactSummary(Guid Id, string FullName, string Email, string Subject, string Language,
    bool IsRead, DateTimeOffset CreatedAtUtc);

public sealed record ContactInbox(string? Search, bool? IsRead, int Page, int TotalPages,
    IReadOnlyList<ContactSummary> Items);

public sealed class ContactStorageException(Exception inner) : Exception("Contact storage is unavailable.", inner);

public interface IContactMessages
{
    Task AddAsync(ContactMessage message, CancellationToken ct);
    Task<ContactInbox> ListAsync(string? search, bool? isRead, int page, CancellationToken ct);
    Task<ContactMessage?> FindAsync(Guid id, CancellationToken ct);
    Task<bool> SetReadAsync(Guid id, bool isRead, CancellationToken ct);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct);
}
