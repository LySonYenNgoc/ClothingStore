using ClothingStore.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClothingStore.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class SystemSettingsController : Controller
{
    private readonly ISystemSettingService _settingService;

    public SystemSettingsController(ISystemSettingService settingService)
    {
        _settingService = settingService;
    }

    public async Task<IActionResult> Index()
    {
        var model = await _settingService.GetGhnSettingsAsync();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateGhnSettings([FromForm] ClothingStore.Models.Configurations.GhnSettings settings)
    {
        if (ModelState.IsValid)
        {
            await _settingService.SetSettingAsync("Ghn_Token", settings.Token ?? "");
            await _settingService.SetSettingAsync("Ghn_ShopId", settings.ShopId.ToString());
            await _settingService.SetSettingAsync("Ghn_FromDistrictId", settings.FromDistrictId?.ToString() ?? "");
            await _settingService.SetSettingAsync("Ghn_FromWardCode", settings.FromWardCode ?? "");
            await _settingService.SetSettingAsync("Ghn_DefaultPackagingWeightInGrams", settings.DefaultPackagingWeightInGrams.ToString());
            await _settingService.SetSettingAsync("Ghn_DefaultPackageLength", settings.DefaultPackageLength.ToString());
            await _settingService.SetSettingAsync("Ghn_DefaultPackageWidth", settings.DefaultPackageWidth.ToString());
            await _settingService.SetSettingAsync("Ghn_DefaultPackageHeight", settings.DefaultPackageHeight.ToString());
            
            TempData["SuccessMessage"] = "Cập nhật cấu hình GHN thành công!";
            return RedirectToAction(nameof(Index));
        }
        
        TempData["ErrorMessage"] = "Dữ liệu không hợp lệ. Vui lòng kiểm tra lại.";
        return View("Index", settings);
    }
}
