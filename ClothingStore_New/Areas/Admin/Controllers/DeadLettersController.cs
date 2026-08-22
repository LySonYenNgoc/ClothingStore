using ClothingStore.Data;
using ClothingStore.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClothingStore.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Manager")]
public class DeadLettersController : Controller
{
    private readonly StoreDbContext _dbContext;

    public DeadLettersController(StoreDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> Index(string? status = null, string? provider = null, int page = 1)
    {
        int pageSize = 50;
        var query = _dbContext.WebhookDeadLetters.AsQueryable();

        if (!string.IsNullOrEmpty(status))
        {
            if (status == "Resolved") query = query.Where(d => d.IsResolved);
            else if (status == "Pending") query = query.Where(d => !d.IsResolved && !d.IsPermanentFailure);
            else if (status == "PermanentFailure") query = query.Where(d => d.IsPermanentFailure);
        }

        if (!string.IsNullOrEmpty(provider))
        {
            query = query.Where(d => d.ProviderCode == provider);
        }

        int totalCount = await query.CountAsync();
        int totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var letters = await query.OrderByDescending(d => d.CreatedAt)
                                 .Skip((page - 1) * pageSize)
                                 .Take(pageSize)
                                 .ToListAsync();
        
        ViewBag.CurrentStatus = status;
        ViewBag.CurrentProvider = provider;
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        
        return View(letters);
    }

    [HttpPost]
    public async Task<IActionResult> Retry(int id)
    {
        var letter = await _dbContext.WebhookDeadLetters.FindAsync(id);
        if (letter == null) return NotFound();

        // Mark as pending to allow background service to pick it up immediately
        letter.IsResolved = false;
        letter.IsPermanentFailure = false;
        letter.RetryCount = 0;
        
        await _dbContext.SaveChangesAsync();
        TempData["Success"] = "Đã đánh dấu thử lại thành công. Background Service sẽ xử lý trong giây lát.";
        
        return RedirectToAction(nameof(Index));
    }
    
    [HttpPost]
    public async Task<IActionResult> MarkResolved(int id)
    {
        var letter = await _dbContext.WebhookDeadLetters.FindAsync(id);
        if (letter == null) return NotFound();

        letter.IsResolved = true;
        letter.ResolvedAt = DateTime.UtcNow;
        
        await _dbContext.SaveChangesAsync();
        TempData["Success"] = "Đã đánh dấu hoàn thành thủ công.";
        
        return RedirectToAction(nameof(Index));
    }
}
