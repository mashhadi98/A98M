using A98M.Domain.Contact;
using Microsoft.EntityFrameworkCore;

namespace A98M.Infrastructure.Contact;

public sealed class ContactContext(DbContextOptions<ContactContext> options) : DbContext(options)
{
    public DbSet<ContactMessage> Messages => Set<ContactMessage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("contact");
        var message = builder.Entity<ContactMessage>();
        message.ToTable("ContactMessages", table => table.HasCheckConstraint("CK_ContactMessages_Language",
            "[Language] IN ('fa', 'en')"));
        message.Property(x => x.FullName).HasMaxLength(ContactMessage.NameLimit);
        message.Property(x => x.Email).HasMaxLength(ContactMessage.EmailLimit);
        message.Property(x => x.Phone).HasMaxLength(ContactMessage.PhoneLimit);
        message.Property(x => x.Subject).HasMaxLength(ContactMessage.SubjectLimit);
        message.Property(x => x.Message).HasMaxLength(ContactMessage.MessageLimit);
        message.Property(x => x.Language).HasMaxLength(2).IsUnicode(false);
        message.HasIndex(x => new { x.CreatedAtUtc, x.Id }).IsDescending();
        message.HasIndex(x => new { x.IsRead, x.CreatedAtUtc, x.Id }).IsDescending(false, true, true);
    }
}
