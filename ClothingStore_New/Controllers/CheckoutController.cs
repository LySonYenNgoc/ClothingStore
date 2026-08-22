using ClothingStore.Models.ViewModels;
using ClothingStore.Services;
using ClothingStore.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;

namespace ClothingStore.Controllers;

public class CheckoutController(
    ICheckoutService checkoutService,
    ICartService cartService,
    ICurrentCustomerService currentCustomerService,
    ICouponService couponService,
    IAprioriRecommendationService aprioriRecommendationService,
    StoreDbContext dbContext,
    IRecommendationEventService recommendationEventService,
    IEnumerable<ClothingStore.Services.Shipping.IShippingFeeService> feeServices,
    ISystemSettingService systemSettingService) : Controller
{
    public async Task<IActionResult> Index([FromQuery] bool guest = false)
    {
        if (User.Identity?.IsAuthenticated != true && !guest)
        {
            return View("LoginOrGuest");
        }

        var model = await checkoutService.GetCheckoutAsync();
        if (model.Cart.IsEmpty)
        {
            TempData["Error"] = "Your cart is empty.";
            return RedirectToAction("Index", "Cart");
        }

        await PopulateCheckoutUpsellsAsync(model);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> CalculateTotals([FromBody] CalculateTotalsRequest request)
    {
        if (request == null) return Json(new { success = false, message = "Invalid request payload." });

        var cart = await cartService.GetCartAsync();
        if (cart.IsEmpty) return BadRequest("Cart is empty");

        var customerId = currentCustomerService.GetCustomerId();
        var subTotal = cart.SubTotal;
        var totalWeight = cart.Items.Sum(x => x.WeightInGrams * x.Quantity);
        var ghnSettings = await systemSettingService.GetGhnSettingsAsync();
        if (totalWeight > 0) totalWeight += ghnSettings.DefaultPackagingWeightInGrams;
        
        var delTypeEnum = Enum.TryParse<ClothingStore.Models.Entities.DeliveryType>(request.DeliveryType, true, out var t) ? t : ClothingStore.Models.Entities.DeliveryType.Internal;
        var feeService = feeServices.FirstOrDefault(s => s.DeliveryType == delTypeEnum) ?? feeServices.FirstOrDefault();
        if (feeService == null) return Json(new { success = false, message = "No shipping fee service found." });
        
        decimal shippingFee = 0;
        try
        {
            shippingFee = await feeService.CalculateFeeAsync(subTotal, totalWeight, request.ProvinceId, request.DistrictId, request.WardId);
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
        
        decimal discountAmount = 0;
        if (!string.IsNullOrWhiteSpace(request.CouponCode))
        {
            var result = await couponService.ValidateAsync(request.CouponCode, subTotal, customerId);
            if (!result.IsValid)
            {
                return Json(new { success = false, message = result.ErrorMessage });
            }
            discountAmount = result.DiscountAmount;
        }

        var vat = (subTotal - discountAmount) * 0.1m;
        if (vat < 0) vat = 0;
        
        var finalAmount = subTotal + shippingFee - discountAmount + vat;

        return Json(new {
            success = true,
            subTotal,
            shippingFee,
            discountAmount,
            vat,
            finalAmount
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutInputModel input)
    {
        if (!ModelState.IsValid)
        {
            var model = await checkoutService.GetCheckoutAsync(input);
            await PopulateCheckoutUpsellsAsync(model);
            return View("Index", model);
        }

        var result = await checkoutService.PlaceOrderAsync(input);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Could not place order.");
            var model = await checkoutService.GetCheckoutAsync(input);
            await PopulateCheckoutUpsellsAsync(model);
            return View("Index", model);
        }

        // For online payment methods — redirect to payment info page
        var pm = input.PaymentMethod;
        if (pm is "BankTransfer" or "MoMo" or "ZaloPay")
        {
            return RedirectToAction(nameof(PaymentPending), new { orderCode = result.OrderCode, paymentMethod = pm });
        }

        await TrackPurchaseAsync(result.OrderCode);
        return RedirectToAction(nameof(Success), new { orderCode = result.OrderCode });
    }

    public async Task<IActionResult> Success(string orderCode)
    {
        if (string.IsNullOrWhiteSpace(orderCode))
        {
            return NotFound();
        }

        var model = await checkoutService.GetOrderSuccessAsync(orderCode);
        return model is null ? NotFound() : View(model);
    }

    public async Task<IActionResult> PaymentPending(string orderCode, string paymentMethod)
    {
        if (string.IsNullOrWhiteSpace(orderCode))
            return NotFound();

        var model = await checkoutService.GetPaymentPendingAsync(orderCode, paymentMethod);
        return model is null ? NotFound() : View(model);
    }

    private async Task PopulateCheckoutUpsellsAsync(CheckoutViewModel model)
    {
        var cartProductIds = model.Cart.Items
            .Select(x => x.ProductID)
            .Distinct()
            .ToList();

        var products = await aprioriRecommendationService.GetCartRecommendationsAsync(
            cartProductIds,
            6,
            currentCustomerService.GetCustomerId());
        model.CheckoutUpsellProducts = products.Select(ProductService.MapCard).ToList();
    }

    private async Task TrackPurchaseAsync(string? orderCode)
    {
        if (string.IsNullOrWhiteSpace(orderCode))
            return;

        var items = await dbContext.OrderDetails
            .AsNoTracking()
            .Where(x => x.Order.OrderCode == orderCode)
            .Select(x => new { x.VariantID })
            .ToListAsync();

        foreach (var item in items)
        {
            await recommendationEventService.TrackAsync(
                RecommendationEventTypes.Purchase,
                variantId: item.VariantID);
        }
    }
}

public class CalculateTotalsRequest
{
    public string? CouponCode { get; set; }
    public string DeliveryType { get; set; } = "Internal";
    public int? ProvinceId { get; set; }
    public int? DistrictId { get; set; }
    public int? WardId { get; set; }
}
