using ClothingStore.Attributes;
using ClothingStore.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClothingStore.Areas.Admin.Controllers;

[Area("Admin")]
[RequirePermission("Dashboard.View")]
public class RecommendationEventsController(StoreDbContext dbContext) : Controller
{
    public async Task<IActionResult> Index(
        string? eventType = null,
        string? keyword = null,
        int? customerId = null,
        string? sessionKey = null)
    {
        var query = dbContext.CustomerProductEvents.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(eventType))
            query = query.Where(x => x.EventType == eventType);

        if (!string.IsNullOrWhiteSpace(keyword))
            query = query.Where(x => x.Keyword != null && x.Keyword.Contains(keyword));

        if (customerId.HasValue)
            query = query.Where(x => x.CustomerId == customerId.Value);

        if (!string.IsNullOrWhiteSpace(sessionKey))
            query = query.Where(x => x.SessionKey == sessionKey);

        var stats = await query
            .GroupBy(x => x.EventType)
            .Select(g => new
            {
                EventType = g.Key,
                Count = g.Count(),
                Score = g.Sum(x => x.Score)
            })
            .ToListAsync();

        var totalCount = await query.CountAsync();
        var totalScore = await query.SumAsync(x => (int?)x.Score) ?? 0;
        var events = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.EventId)
            .Take(100)
            .ToListAsync();

        ViewBag.EventType = eventType;
        ViewBag.Keyword = keyword;
        ViewBag.CustomerId = customerId;
        ViewBag.SessionKey = sessionKey;
        ViewBag.TotalCount = totalCount;
        ViewBag.TotalScore = totalScore;
        ViewBag.EventCounts = stats.ToDictionary(x => x.EventType, x => x.Count);
        ViewBag.EventScores = stats.ToDictionary(x => x.EventType, x => x.Score);

        return View(events);
    }
}
