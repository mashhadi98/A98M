using System.Data.Common;
using A98M.Application.Contact;
using A98M.Domain.Contact;
using Microsoft.EntityFrameworkCore;

namespace A98M.Infrastructure.Contact;

internal sealed class ContactMessages(ContactContext db) : IContactMessages
{
    private const int PageSize = 20;

    public async Task AddAsync(ContactMessage message, CancellationToken ct)
    {
        db.Messages.Add(message);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (Exception exception) when (exception is DbUpdateException or DbException)
        {
            throw new ContactStorageException(exception);
        }
    }

    public async Task<ContactInbox> ListAsync(string? search, bool? isRead, int page, CancellationToken ct)
    {
        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        if (search?.Length > 254)
            search = search[..254];
        var query = db.Messages.AsNoTracking();
        if (isRead.HasValue)
            query = query.Where(item => item.IsRead == isRead.Value);
        if (search is not null)
            query = query.Where(item => item.FullName.Contains(search) || item.Email.Contains(search) ||
                                        item.Subject.Contains(search));
        var total = await query.CountAsync(ct);
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, pages);
        var items = await query.OrderByDescending(item => item.CreatedAtUtc).ThenByDescending(item => item.Id)
            .Skip((page - 1) * PageSize).Take(PageSize)
            .Select(item => new ContactSummary(item.Id, item.FullName, item.Email, item.Subject,
                item.Language, item.IsRead, item.CreatedAtUtc)).ToListAsync(ct);
        return new(search, isRead, page, pages, items);
    }

    public Task<ContactMessage?> FindAsync(Guid id, CancellationToken ct) =>
        db.Messages.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, ct);

    public async Task<bool> SetReadAsync(Guid id, bool isRead, CancellationToken ct) =>
        await db.Messages.Where(item => item.Id == id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.IsRead, isRead), ct) != 0;

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct) =>
        await db.Messages.Where(item => item.Id == id).ExecuteDeleteAsync(ct) != 0;
}
