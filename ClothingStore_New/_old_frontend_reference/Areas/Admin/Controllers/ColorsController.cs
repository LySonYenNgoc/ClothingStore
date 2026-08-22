using ClothingStore.Attributes;
using ClothingStore.Data;
using ClothingStore.Models.Entities;
using ClothingStore.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClothingStore.Areas.Admin.Controllers;

[Area("Admin")]
[RequirePermission("Product.Manage")]
public class ColorsController(StoreDbContext dbContext) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await BuildPageModelAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ColorFormViewModel model)
    {
        Normalize(model);
        await ValidateUniqueNameAsync(model);

        if (!ModelState.IsValid)
        {
            return View("Index", await BuildPageModelAsync(model));
        }

        dbContext.Colors.Add(new Color
        {
            ColorName = model.ColorName,
            HexCode = model.HexCode.ToUpperInvariant(),
            IsActive = model.IsActive
        });
        await dbContext.SaveChangesAsync();

        TempData["Success"] = "Đã thêm màu sắc mới.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ColorFormViewModel model)
    {
        Normalize(model);
        await ValidateUniqueNameAsync(model);

        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ", ModelState.Values
                .SelectMany(value => value.Errors)
                .Select(error => error.ErrorMessage));
            return RedirectToAction(nameof(Index));
        }

        var color = await dbContext.Colors.FindAsync(model.ColorID);
        if (color is null) return NotFound();

        color.ColorName = model.ColorName;
        color.HexCode = model.HexCode.ToUpperInvariant();
        color.IsActive = model.IsActive;
        await dbContext.SaveChangesAsync();

        TempData["Success"] = "Đã cập nhật màu sắc.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int id)
    {
        var color = await dbContext.Colors.FindAsync(id);
        if (color is null) return NotFound();

        color.IsActive = !color.IsActive;
        await dbContext.SaveChangesAsync();

        TempData["Success"] = color.IsActive
            ? "Đã kích hoạt màu sắc."
            : "Đã ẩn màu sắc. Các biến thể cũ vẫn được giữ nguyên.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<AdminColorPageViewModel> BuildPageModelAsync(ColorFormViewModel? form = null)
    {
        return new AdminColorPageViewModel
        {
            Colors = await dbContext.Colors
                .AsNoTracking()
                .OrderByDescending(color => color.IsActive)
                .ThenBy(color => color.ColorName)
                .ToListAsync(),
            Form = form ?? new ColorFormViewModel()
        };
    }

    private static void Normalize(ColorFormViewModel model)
    {
        model.ColorName = model.ColorName.Trim();
        model.HexCode = model.HexCode;
    }

    private async Task ValidateUniqueNameAsync(ColorFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.ColorName)) return;

        var duplicate = await dbContext.Colors.AnyAsync(color =>
            color.ColorID != model.ColorID &&
            color.ColorName.ToLower() == model.ColorName.ToLower());

        if (duplicate)
        {
            ModelState.AddModelError(nameof(model.ColorName), "Tên màu sắc đã tồn tại.");
        }
    }
}
