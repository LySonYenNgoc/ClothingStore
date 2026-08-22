using System.Diagnostics;
using ClothingStore.Models;
using ClothingStore.Models.ViewModels;
using ClothingStore.Repositories;
using ClothingStore.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClothingStore.Controllers;

public class HomeController(
    IProductService productService,
    ICurrentCustomerService currentCustomerService,
    IReviewService reviewService,
    IRecommendationEventService recommendationEventService,
    IProductRecommendationService productRecommendationService,
    IHomeFeaturedCollectionService homeFeaturedCollectionService) : Controller
{
    public async Task<IActionResult> Index(
        string? search = null,
        int? categoryId = null,
        string? gender = null,
        int? colorId = null,
        int? sizeId = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        string? sortBy = null,
        int page = 1)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            await recommendationEventService.TrackAsync(RecommendationEventTypes.Search, keyword: search);
        }

        var filter = new ProductFilter(search, categoryId, gender, colorId, sizeId, minPrice, maxPrice, page, 4, sortBy);
        var productListModel = await productService.GetProductListAsync(filter);
        productListModel.SortBy = sortBy;

        var bestSellersList = await productService.GetDynamicBestSellingProductsAsync(4);
        var homeFeaturedCollection = await homeFeaturedCollectionService.GetHomeFeaturedCollectionAsync(4);
        var recommendedProducts = (await productRecommendationService.GetRecommendedProductsForCurrentUserAsync(8))
            .Select(ProductService.MapCard)
            .ToList();

        var model = new HomeViewModel
        {
            ShopProducts = productListModel,
            BestSellers = bestSellersList,
            HomeFeaturedCollection = homeFeaturedCollection,
            RecommendedProducts = recommendedProducts
        };

        return View(model);
    }

    public async Task<IActionResult> ShopAll(
        string? search = null,
        int? categoryId = null,
        string? gender = null,
        int? colorId = null,
        int? sizeId = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        string? sortBy = null,
        int page = 1)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            await recommendationEventService.TrackAsync(RecommendationEventTypes.Search, keyword: search);
        }

        var filter = new ProductFilter(search, categoryId, gender, colorId, sizeId, minPrice, maxPrice, page, 12, sortBy);
        var model  = await productService.GetProductListAsync(filter);
        model.SortBy = sortBy;
        return View(model);
    }

    public IActionResult Collections()
    {
        return View();
    }

    public IActionResult About()
    {
        return View();
    }

    public async Task<IActionResult> Details(int id, bool fromCard = false)
    {
        var model = await productService.GetProductDetailsAsync(id);
        if (model != null)
        {
            if (fromCard)
            {
                await recommendationEventService.TrackAsync(RecommendationEventTypes.ClickProduct, productId: id);
            }

            await recommendationEventService.TrackAsync(RecommendationEventTypes.ViewProduct, productId: id);

            model.RelatedProducts = (await productRecommendationService.GetRelatedProductsAsync(id, 8))
                .Select(ProductService.MapCard)
                .ToList();

            var customerId = currentCustomerService.GetCustomerId();
            if (customerId.HasValue)
            {
                model.CanReview = await reviewService.CanUserReviewProductAsync(customerId.Value, id);
            }
        }
        return model is null ? NotFound() : View(model);
    }

    [HttpGet("Products/Details/{slug}")]
    public async Task<IActionResult> ProductBySlug(string slug, bool fromCard = false)
    {
        var model = await productService.GetProductBySlugAsync(slug);
        if (model != null)
        {
            if (fromCard)
            {
                await recommendationEventService.TrackAsync(RecommendationEventTypes.ClickProduct, productId: model.ProductID);
            }

            await recommendationEventService.TrackAsync(RecommendationEventTypes.ViewProduct, productId: model.ProductID);

            model.RelatedProducts = (await productRecommendationService.GetRelatedProductsAsync(model.ProductID, 8))
                .Select(ProductService.MapCard)
                .ToList();

            var customerId = currentCustomerService.GetCustomerId();
            if (customerId.HasValue)
            {
                model.CanReview = await reviewService.CanUserReviewProductAsync(customerId.Value, model.ProductID);
            }
        }
        return model is null ? NotFound() : View("Details", model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
