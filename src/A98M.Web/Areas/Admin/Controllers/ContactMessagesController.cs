using A98M.Application.Contact;
using Microsoft.AspNetCore.Mvc;

namespace A98M.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Route("Admin/ContactMessages")]
public sealed class ContactMessagesController(IContactMessages messages) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? q, bool? isRead, int page = 1, CancellationToken ct = default) =>
        View(await messages.ListAsync(q, isRead, page, ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var message = await messages.FindAsync(id, ct);
        return message is null ? NotFound() : View(message);
    }

    [HttpGet("{id:guid}/delete")]
    public async Task<IActionResult> ConfirmDelete(Guid id, CancellationToken ct)
    {
        var message = await messages.FindAsync(id, ct);
        return message is null ? NotFound() : View(message);
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> SetRead(Guid id, [FromForm] bool? isRead, CancellationToken ct)
    {
        if (isRead is null)
            return BadRequest();
        return await messages.SetReadAsync(id, isRead.Value, ct)
            ? RedirectToAction(nameof(Details), new { id }) : NotFound();
    }

    [HttpPost("{id:guid}/delete")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (!await messages.DeleteAsync(id, ct))
            return NotFound();
        TempData["BlogMessage"] = "Message deleted.";
        return RedirectToAction(nameof(Index));
    }
}
