using ClothingStore.Data;
using ClothingStore.Helpers;
using ClothingStore.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClothingStore.Attributes;
using Microsoft.Extensions.Caching.Distributed;

namespace ClothingStore.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize]
public class ShipmentsController(StoreDbContext dbContext) : Controller
{
    [RequirePermission("Order.Manage")]
    public async Task<IActionResult> Index(string? status, string? providerCode, int page = 1, int pageSize = 20)
    {
        var query = dbContext.Shipments
            .AsNoTracking()
            .Include(s => s.Order)
            .Include(s => s.ShippingProvider)
            .AsQueryable();

        if (!string.IsNullOrEmpty(status))
        {
            query = query.Where(s => s.Status == status);
        }

        if (!string.IsNullOrEmpty(providerCode))
        {
            query = query.Where(s => s.ShippingProvider.ProviderCode == providerCode);
        }

        var totalRecords = await query.CountAsync();
        var shipments = await query
            .OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.TotalRecords = totalRecords;
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = (int)Math.Ceiling((double)totalRecords / pageSize);
        ViewBag.CurrentStatus = status;
        ViewBag.CurrentProviderCode = providerCode;

        // Delivery Metrics
        var shipmentStats = await dbContext.Shipments
            .GroupBy(s => s.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        var totalShipments = shipmentStats.Sum(x => x.Count);
        var delivered = shipmentStats.Where(x => x.Status == "Delivered").Sum(x => x.Count);
        var failed = shipmentStats.Where(x => x.Status == "Failed" || x.Status == "Creation_Failed").Sum(x => x.Count);
        var inTransit = shipmentStats.Where(x => x.Status == "InTransit" || x.Status == "Picking").Sum(x => x.Count);
        var creationFailed = shipmentStats.Where(x => x.Status == "Creation_Failed").Sum(x => x.Count);

        ViewBag.TotalShipments = totalShipments;
        ViewBag.DeliveredShipments = delivered;
        ViewBag.FailedShipments = failed;
        ViewBag.InTransitShipments = inTransit;

        // Webhook Metrics
        var webhookStats = await dbContext.WebhookAudits
            .GroupBy(w => w.IsSuccess)
            .Select(g => new { IsSuccess = g.Key, Count = g.Count() })
            .ToListAsync();

        var webhookSuccess = webhookStats.Where(x => x.IsSuccess).Sum(x => x.Count);
        var webhookFailed = webhookStats.Where(x => !x.IsSuccess).Sum(x => x.Count);
        var totalWebhooks = webhookSuccess + webhookFailed;
        var deadLetters = await dbContext.WebhookDeadLetters.CountAsync();

        ViewBag.WebhookSuccess = webhookSuccess;
        ViewBag.WebhookFailed = webhookFailed;
        ViewBag.DeadLetters = deadLetters;

        // SLA Metrics
        // Delivery Success Rate
        double deliverySuccessRate = totalShipments > 0 ? (double)delivered / totalShipments : 1;
        // Webhook Success Rate
        double webhookSuccessRate = totalWebhooks > 0 ? (double)webhookSuccess / totalWebhooks : 1;
        // Shipment Creation Success Rate (excluding Creation_Failed)
        double creationSuccessRate = totalShipments > 0 ? (double)(totalShipments - creationFailed) / totalShipments : 1;

        ViewBag.DeliverySuccessRate = deliverySuccessRate * 100;
        ViewBag.WebhookSuccessRate = webhookSuccessRate * 100;
        ViewBag.CreationSuccessRate = creationSuccessRate * 100;

        // Health Score (Formula: 40% Delivery Success, 30% Webhook Success, 20% Creation Success, 10% API Availability)
        // Assume API availability is 100% for now unless circuit breaker is open (hard to detect statically, will assume 100%)
        double healthScore = (deliverySuccessRate * 40) + (webhookSuccessRate * 30) + (creationSuccessRate * 20) + 10;
        ViewBag.HealthScore = healthScore;

        return View(shipments);
    }

    [RequirePermission("Order.Manage")]
    public async Task<IActionResult> Details(
        [FromServices] StoreDbContext ctx, 
        [FromServices] Microsoft.Extensions.Caching.Distributed.IDistributedCache cache,
        int id)
    {
        var cacheKey = $"AdminShipmentDetail_{id}";
        Shipment? shipment = null;
        try
        {
            var cachedData = await cache.GetStringAsync(cacheKey);
            if (!string.IsNullOrEmpty(cachedData))
            {
                shipment = System.Text.Json.JsonSerializer.Deserialize<Shipment>(cachedData, new System.Text.Json.JsonSerializerOptions { ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.Preserve });
            }
        }
        catch (Exception)
        {
            // Ignore Redis error
        }

        if (shipment == null)
        {
            shipment = await ctx.Shipments
                .AsNoTracking()
                .Include(s => s.Order)
                .Include(s => s.ShippingProvider)
                .Include(s => s.Events.OrderByDescending(e => e.CreatedAt))
                .FirstOrDefaultAsync(s => s.ShipmentId == id);

            if (shipment != null)
            {
                var options = new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromSeconds(30));
                try
                {
                    await cache.SetStringAsync(cacheKey, System.Text.Json.JsonSerializer.Serialize(shipment, new System.Text.Json.JsonSerializerOptions { ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.Preserve }), options);
                }
                catch (Exception)
                {
                    // Ignore Redis error
                }
            }
        }

        if (shipment == null) return NotFound();

        return View(shipment);
    }

    [HttpPost]
    [RequirePermission("Order.Manage")]
    public async Task<IActionResult> Cancel(
        [FromServices] StoreDbContext ctx, 
        [FromServices] IEnumerable<ClothingStore.Services.Shipping.IShippingProvider> providers, 
        [FromServices] Microsoft.Extensions.Caching.Distributed.IDistributedCache cache,
        int id)
    {
        var shipment = await ctx.Shipments.Include(s => s.ShippingProvider).FirstOrDefaultAsync(s => s.ShipmentId == id);
        if (shipment == null || string.IsNullOrEmpty(shipment.TrackingCode)) return NotFound();

        var provider = providers.FirstOrDefault(p => p.ProviderCode == shipment.ShippingProvider.ProviderCode);
        if (provider != null)
        {
            var success = await provider.CancelShipmentAsync(shipment.TrackingCode);
            if (success)
            {
                shipment.Status = "Cancelled";
                shipment.UpdatedAt = DateTime.UtcNow;
                shipment.Events.Add(new ShipmentEvent
                {
                    Status = "Cancelled",
                    Description = "Shipment cancelled by Admin",
                    CreatedAt = DateTime.UtcNow
                });
                await ctx.SaveChangesAsync();
                try { await cache.RemoveAsync($"AdminShipmentDetail_{id}"); } catch (Exception) { }
                TempData["SuccessMessage"] = "Hủy đơn giao hàng thành công.";
            }
            else
            {
                TempData["ErrorMessage"] = "Không thể hủy đơn giao hàng trên hệ thống của nhà vận chuyển.";
            }
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [RequirePermission("Order.Manage")]
    public async Task<IActionResult> SyncTracking(
        [FromServices] StoreDbContext ctx, 
        [FromServices] IEnumerable<ClothingStore.Services.Shipping.IShippingProvider> providers, 
        [FromServices] Microsoft.Extensions.Caching.Distributed.IDistributedCache cache,
        int id)
    {
        var shipment = await ctx.Shipments.Include(s => s.ShippingProvider).FirstOrDefaultAsync(s => s.ShipmentId == id);
        if (shipment == null || string.IsNullOrEmpty(shipment.TrackingCode)) return NotFound();

        var provider = providers.FirstOrDefault(p => p.ProviderCode == shipment.ShippingProvider.ProviderCode);
        if (provider != null)
        {
            var tracking = await provider.GetTrackingAsync(shipment.TrackingCode);
            if (tracking.Success && tracking.Status != shipment.Status && tracking.Status != null)
            {
                shipment.Status = tracking.Status;
                shipment.UpdatedAt = DateTime.UtcNow;
                shipment.Events.Add(new ShipmentEvent
                {
                    Status = tracking.Status,
                    Description = $"Manual sync: {tracking.ProviderStatus}",
                    CreatedAt = DateTime.UtcNow
                });
                await ctx.SaveChangesAsync();
                try { await cache.RemoveAsync($"AdminShipmentDetail_{id}"); } catch (Exception) { }
                TempData["SuccessMessage"] = $"Đồng bộ trạng thái thành công: {tracking.Status}";
            }
            else if (!tracking.Success)
            {
                TempData["ErrorMessage"] = $"Lỗi đồng bộ: {tracking.ErrorMessage}";
            }
            else
            {
                TempData["SuccessMessage"] = "Trạng thái đã được cập nhật mới nhất.";
            }
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}
