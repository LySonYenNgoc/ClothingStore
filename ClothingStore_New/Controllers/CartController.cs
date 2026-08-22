using ClothingStore.Models.ViewModels;
using ClothingStore.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClothingStore.Controllers;

public class CartController(
    ICartService cartService,
    IProductService productService,
    IAprioriRecommendationService aprioriRecommendationService,
    IRecommendationEventService recommendationEventService,
    ICurrentCustomerService currentCustomerService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var cart = await cartService.GetCartAsync();
        cart.RecommendedProducts = await productService.GetRecommendedProductsAsync(cart.Items, 4);
        var cartProductIds = cart.Items.Select(x => x.ProductID).Distinct().ToList();
        var boughtTogether = await aprioriRecommendationService.GetCartRecommendationsAsync(
            cartProductIds,
            8,
            currentCustomerService.GetCustomerId());
        cart.BoughtTogetherProducts = boughtTogether.Select(ProductService.MapCard).ToList();
        return View(cart);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(AddToCartInputModel input)
    {
        var isAjax = Request.Headers["X-Requested-With"] == "XMLHttpRequest" || 
                     (Request.ContentType?.Contains("application/json") == true);

        if (!ModelState.IsValid)
        {
            if (isAjax) return Json(new { success = false, message = "Please choose a valid variant and quantity." });
            TempData["Error"] = "Please choose a valid variant and quantity.";
            return RedirectToAction("Index", "Home");
        }

        var error = await cartService.AddItemAsync(input);
        if (error is not null)
        {
            if (isAjax) return Json(new { success = false, message = error });
            TempData["Error"] = error;
            return RedirectToAction("Details", "Home", new { id = Request.Form["ProductID"].ToString() });
        }

        if (isAjax)
        {
            await recommendationEventService.TrackAsync(
                RecommendationEventTypes.AddToCart,
                variantId: input.VariantID);
            return await CartJsonAsync("Item added to cart.");
        }

        await recommendationEventService.TrackAsync(
            RecommendationEventTypes.AddToCart,
            variantId: input.VariantID);

        TempData["Success"] = "Item added to cart.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int cartItemId, int quantity)
    {
        var isAjax = Request.Headers["X-Requested-With"] == "XMLHttpRequest";
        var error = await cartService.UpdateQuantityAsync(cartItemId, quantity);
        if (error is not null)
        {
            if (isAjax) return Json(new { success = false, message = error });
            TempData["Error"] = error;
        }

        if (isAjax) return await CartJsonAsync("Cart updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int cartItemId)
    {
        var isAjax = Request.Headers["X-Requested-With"] == "XMLHttpRequest";
        await cartService.RemoveItemAsync(cartItemId);
        if (isAjax) return await CartJsonAsync("Item removed from cart.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<JsonResult> CartJsonAsync(string message)
    {
        var cart = await cartService.GetCartAsync();
        return Json(new
        {
            success = true,
            message,
            totalItems = cart.TotalItems,
            subTotal = cart.SubTotal,
            items = cart.Items.Select(item => new
            {
                item.CartItemID,
                item.VariantID,
                item.ProductID,
                item.ProductName,
                item.ProductSlug,
                item.ThumbnailUrl,
                item.SizeCode,
                item.ColorName,
                item.HexCode,
                item.Quantity,
                item.AvailableStock,
                item.UnitPrice,
                item.OriginalPrice,
                item.HasDiscount,
                item.LineTotal,
                item.Savings
            })
        });
    }
}
