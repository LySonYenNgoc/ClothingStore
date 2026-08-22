namespace ClothingStore.Models.Configurations;

public class GhnSettings
{
    public string Token { get; set; } = string.Empty;
    public int ShopId { get; set; }
    public int? FromDistrictId { get; set; }
    public string? FromWardCode { get; set; }
    public string WebhookSecret { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://online-gateway.ghn.vn/shiip/public-api/";
    public int DefaultPackagingWeightInGrams { get; set; } = 150;
    public int DefaultPackageLength { get; set; } = 10;
    public int DefaultPackageWidth { get; set; } = 10;
    public int DefaultPackageHeight { get; set; } = 5;
}
