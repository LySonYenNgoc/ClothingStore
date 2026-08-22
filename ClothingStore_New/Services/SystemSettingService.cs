using ClothingStore.Data;
using ClothingStore.Models.Configurations;
using ClothingStore.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace ClothingStore.Services;

public class SystemSettingService : ISystemSettingService
{
    private readonly StoreDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly GhnSettings _defaultGhnSettings;
    private static readonly string CachePrefix = "SysSetting_";

    public SystemSettingService(StoreDbContext context, IMemoryCache cache, IOptionsSnapshot<GhnSettings> ghnSettings)
    {
        _context = context;
        _cache = cache;
        _defaultGhnSettings = ghnSettings.Value;
    }

    public async Task<string?> GetSettingAsync(string key)
    {
        var cacheKey = CachePrefix + key;
        if (!_cache.TryGetValue(cacheKey, out string? value))
        {
            var setting = await _context.SystemSettings.FirstOrDefaultAsync(s => s.Key == key);
            value = setting?.Value;
            
            // Cache for 30 minutes, or you can use absolute expiration
            var cacheEntryOptions = new MemoryCacheEntryOptions()
                .SetSlidingExpiration(TimeSpan.FromMinutes(30));

            _cache.Set(cacheKey, value, cacheEntryOptions);
        }

        return value;
    }

    public async Task SetSettingAsync(string key, string value, string? description = null)
    {
        var setting = await _context.SystemSettings.FirstOrDefaultAsync(s => s.Key == key);
        if (setting == null)
        {
            setting = new SystemSetting
            {
                Key = key,
                Value = value,
                Description = description,
                UpdatedAt = DateTime.UtcNow
            };
            _context.SystemSettings.Add(setting);
        }
        else
        {
            setting.Value = value;
            if (description != null) setting.Description = description;
            setting.UpdatedAt = DateTime.UtcNow;
            _context.SystemSettings.Update(setting);
        }

        await _context.SaveChangesAsync();
        
        // Invalidate cache
        _cache.Remove(CachePrefix + key);
    }

    public async Task<GhnSettings> GetGhnSettingsAsync()
    {
        var token = await GetSettingAsync("Ghn_Token");
        var shopIdStr = await GetSettingAsync("Ghn_ShopId");
        var packagingWeightStr = await GetSettingAsync("Ghn_DefaultPackagingWeightInGrams");
        var packageLengthStr = await GetSettingAsync("Ghn_DefaultPackageLength");
        var packageWidthStr = await GetSettingAsync("Ghn_DefaultPackageWidth");
        var packageHeightStr = await GetSettingAsync("Ghn_DefaultPackageHeight");
        var baseUrl = await GetSettingAsync("Ghn_BaseUrl");
        var fromDistrictIdStr = await GetSettingAsync("Ghn_FromDistrictId");
        var fromWardCode = await GetSettingAsync("Ghn_FromWardCode");
        var webhookSecret = await GetSettingAsync("Ghn_WebhookSecret");

        return new GhnSettings
        {
            Token = token ?? _defaultGhnSettings.Token,
            ShopId = int.TryParse(shopIdStr, out var sid) ? sid : _defaultGhnSettings.ShopId,
            DefaultPackagingWeightInGrams = int.TryParse(packagingWeightStr, out var pw) ? pw : _defaultGhnSettings.DefaultPackagingWeightInGrams,
            DefaultPackageLength = int.TryParse(packageLengthStr, out var pl) ? pl : _defaultGhnSettings.DefaultPackageLength,
            DefaultPackageWidth = int.TryParse(packageWidthStr, out var pwid) ? pwid : _defaultGhnSettings.DefaultPackageWidth,
            DefaultPackageHeight = int.TryParse(packageHeightStr, out var ph) ? ph : _defaultGhnSettings.DefaultPackageHeight,
            BaseUrl = baseUrl ?? _defaultGhnSettings.BaseUrl,
            FromDistrictId = int.TryParse(fromDistrictIdStr, out var did) ? did : _defaultGhnSettings.FromDistrictId,
            FromWardCode = fromWardCode ?? _defaultGhnSettings.FromWardCode,
            WebhookSecret = webhookSecret ?? _defaultGhnSettings.WebhookSecret
        };
    }
}
