using System.Text.Json.Serialization;

namespace ClothingStore.Services.Shipping;

public class GhnProvince
{
    [JsonPropertyName("ProvinceID")]
    public int ProvinceID { get; set; }
    
    [JsonPropertyName("ProvinceName")]
    public string ProvinceName { get; set; } = string.Empty;
}

public class GhnDistrict
{
    [JsonPropertyName("DistrictID")]
    public int DistrictID { get; set; }
    
    [JsonPropertyName("ProvinceID")]
    public int ProvinceID { get; set; }
    
    [JsonPropertyName("DistrictName")]
    public string DistrictName { get; set; } = string.Empty;
}

public class GhnWard
{
    [JsonPropertyName("WardCode")]
    public string WardCode { get; set; } = string.Empty;
    
    [JsonPropertyName("DistrictID")]
    public int DistrictID { get; set; }
    
    [JsonPropertyName("WardName")]
    public string WardName { get; set; } = string.Empty;
}

public class GhnBaseResponse<T>
{
    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("data")]
    public T? Data { get; set; }
}
