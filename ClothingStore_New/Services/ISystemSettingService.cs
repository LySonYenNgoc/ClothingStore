using ClothingStore.Models.Configurations;

namespace ClothingStore.Services;

public interface ISystemSettingService
{
    Task<string?> GetSettingAsync(string key);
    Task SetSettingAsync(string key, string value, string? description = null);
    
    // Helper to get GHN Settings easily
    Task<GhnSettings> GetGhnSettingsAsync();
}
