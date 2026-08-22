using System.Collections.Generic;

namespace ClothingStore.Models.ViewModels;

public class HomeViewModel
{
    public List<ProductCardViewModel> BestSellers { get; set; } = [];
    public List<ProductCardViewModel> RecommendedProducts { get; set; } = [];
    public HomeFeaturedCollectionViewModel? HomeFeaturedCollection { get; set; }
    public ProductListViewModel ShopProducts { get; set; } = new();
}

public class HomeFeaturedCollectionViewModel
{
    public int CollectionId { get; set; }
    public string CollectionName { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public List<ProductCardViewModel> Products { get; set; } = [];
}
