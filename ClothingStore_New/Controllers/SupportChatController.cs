using ClothingStore.Data;
using ClothingStore.Models.Entities;
using ClothingStore.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClothingStore.Controllers;

[Authorize]
public class SupportChatController(
    StoreDbContext dbContext,
    ICurrentCustomerService currentCustomerService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var userId = currentCustomerService.GetUserId();
        if (!userId.HasValue)
        {
            return Challenge();
        }

        var session = await GetOrCreateSessionAsync(userId.Value);
        return View(session);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Send(string content)
    {
        var userId = currentCustomerService.GetUserId();
        if (!userId.HasValue)
        {
            return Challenge();
        }

        if (!string.IsNullOrWhiteSpace(content))
        {
            var session = await GetOrCreateSessionAsync(userId.Value);
            dbContext.ChatMessages.Add(new ChatMessage
            {
                SessionID = session.SessionID,
                Content = content.Trim(),
                IsFromUser = true,
                Timestamp = DateTime.UtcNow
            });
            await dbContext.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<ChatSession> GetOrCreateSessionAsync(int userId)
    {
        var session = await dbContext.ChatSessions
            .Include(x => x.ChatMessages.OrderBy(m => m.Timestamp))
            .Where(x => x.UserId == userId && x.EndedAt == null)
            .OrderByDescending(x => x.StartedAt)
            .FirstOrDefaultAsync();

        if (session is not null)
        {
            return session;
        }

        session = new ChatSession
        {
            UserId = userId,
            StartedAt = DateTime.UtcNow
        };
        dbContext.ChatSessions.Add(session);
        await dbContext.SaveChangesAsync();

        return await dbContext.ChatSessions
            .Include(x => x.ChatMessages.OrderBy(m => m.Timestamp))
            .FirstAsync(x => x.SessionID == session.SessionID);
    }
}
