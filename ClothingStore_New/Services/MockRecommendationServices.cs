using ClothingStore.Models.Entities;
using ClothingStore.Models.ViewModels;

namespace ClothingStore.Services;

public enum RecommendationEventTypes
{
    Search,
    ClickProduct,
    ViewProduct,
    Purchase,
    AddToCart
}

public interface IRecommendationEventService
{
    Task TrackAsync(RecommendationEventTypes eventType, string? keyword = null, int? productId = null, int? variantId = null);
}

public class RecommendationEventService : IRecommendationEventService
{
    public Task TrackAsync(RecommendationEventTypes eventType, string? keyword = null, int? productId = null, int? variantId = null)
    {
        return Task.CompletedTask;
    }
}

public interface ISearchRankingService
{
    Task<List<int>> RankSearchResultIdsForCurrentUserAsync(List<int> filteredIds, string? keyword, int count);
}

public class SearchRankingService : ISearchRankingService
{
    public Task<List<int>> RankSearchResultIdsForCurrentUserAsync(List<int> filteredIds, string? keyword, int count)
    {
        return Task.FromResult(filteredIds);
    }
}

public interface IProductRecommendationService 
{
    Task<List<Product>> GetRelatedProductsAsync(int productId, int count);
    Task<List<Product>> GetRecommendedProductsForCurrentUserAsync(int count);
}

public class ProductRecommendationService : IProductRecommendationService 
{
    public Task<List<Product>> GetRelatedProductsAsync(int productId, int count)
    {
        return Task.FromResult(new List<Product>());
    }

    public Task<List<Product>> GetRecommendedProductsForCurrentUserAsync(int count)
    {
        return Task.FromResult(new List<Product>());
    }
}

public interface IHomeFeaturedCollectionService 
{
    Task<HomeFeaturedCollectionViewModel?> GetHomeFeaturedCollectionAsync(int count);
}
public class HomeFeaturedCollectionService : IHomeFeaturedCollectionService 
{
    public const string HomeFeaturedCategorySettingKey = "HomeFeaturedCategory";

    public Task<HomeFeaturedCollectionViewModel?> GetHomeFeaturedCollectionAsync(int count)
    {
        return Task.FromResult<HomeFeaturedCollectionViewModel?>(null);
    }
}

public interface IAprioriRecommendationService 
{
    Task<List<Product>> GetCartRecommendationsAsync(List<int> productIds, int count, int? customerId);
}

public class AprioriRecommendationService : IAprioriRecommendationService 
{
    public Task<List<Product>> GetCartRecommendationsAsync(List<int> productIds, int count, int? customerId)
    {
        return Task.FromResult(new List<Product>());
    }
}

public class GeminiChatbotService
{
    public Task<string> GetChatResponseAsync(string message, int? productId, int? userId)
    {
        return Task.FromResult("Xin chào, tôi là AI hỗ trợ tư vấn bán hàng.");
    }
}

public static class ChatStateManager
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, DateTime> _waitingSessions = new();

    public static void MarkWaitingForHuman(int sessionId)
    {
        _waitingSessions[sessionId] = DateTime.UtcNow;
    }

    public static void MarkAsUnread(int sessionId)
    {
        // Mock implementation
    }

    public static bool IsWaitingForHuman(int sessionId)
    {
        return _waitingSessions.ContainsKey(sessionId);
    }

    public static DateTime? GetHumanRequestedAt(int sessionId)
    {
        if (_waitingSessions.TryGetValue(sessionId, out var dt))
        {
            return dt;
        }
        return null;
    }
}
