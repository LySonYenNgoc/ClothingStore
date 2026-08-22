using ClothingStore.Data;
using ClothingStore.Models.Configurations;
using ClothingStore.Models.Entities;
using ClothingStore.Services.Shipping;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ClothingStore.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize]
public class ShippingSimulationController(
    DemoFailureService failureService,
    IOptionsMonitor<ShippingSettings> shippingSettings,
    MockWebhookGeneratorService webhookGenerator,
    StoreDbContext dbContext) : Controller
{
    public IActionResult Index()
    {
        ViewBag.Mode = shippingSettings.CurrentValue.Mode;
        return View(failureService);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateFailures(DemoFailureService input)
    {
        failureService.CreateShipmentFailurePercent = input.CreateShipmentFailurePercent;
        failureService.TimeoutPercent = input.TimeoutPercent;
        failureService.InvalidWebhookSignaturePercent = input.InvalidWebhookSignaturePercent;
        failureService.TrackingErrorPercent = input.TrackingErrorPercent;

        TempData["Success"] = "Đã cập nhật cấu hình giả lập lỗi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateWebhook(string trackingCode, string status)
    {
        await webhookGenerator.SendWebhookAsync(trackingCode, status, "Generated manually via Simulation Dashboard");
        TempData["Success"] = $"Đã gửi webhook {status} cho {trackingCode}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateDeadLetter()
    {
        dbContext.WebhookDeadLetters.Add(new WebhookDeadLetter
        {
            ProviderCode = "GHN",
            Payload = "{\"mock\":\"deadletter\"}",
            PayloadHash = Guid.NewGuid().ToString(),
            ErrorMessage = "Simulated manual dead letter",
            CreatedAt = DateTime.UtcNow
        });
        await dbContext.SaveChangesAsync();

        TempData["Success"] = "Đã tạo Webhook Dead Letter giả.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateSystemAlert()
    {
        dbContext.SystemAlerts.Add(new SystemAlert
        {
            Severity = "Warning",
            Title = "Simulated Alert",
            Message = "This is a simulated system alert for demonstration.",
            CreatedAt = DateTime.UtcNow
        });
        await dbContext.SaveChangesAsync();

        TempData["Success"] = "Đã tạo System Alert giả.";
        return RedirectToAction(nameof(Index));
    }
}
