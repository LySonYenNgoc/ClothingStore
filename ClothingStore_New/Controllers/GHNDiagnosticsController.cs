using System.Diagnostics;
using System.Text.Json;
using ClothingStore.Models.Configurations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ClothingStore.Controllers;

[Route("api/system/ghn/[action]")]
[ApiController]
public class GHNDiagnosticsController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly GhnSettings _ghnSettings;
    private readonly IConfiguration _configuration;

    public GHNDiagnosticsController(IHttpClientFactory httpClientFactory, IOptions<GhnSettings> ghnSettings, IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _ghnSettings = ghnSettings.Value;
        _configuration = configuration;
    }

    [HttpGet]
    [ActionName("connectivity-test")]
    public async Task<IActionResult> TestConnectivity()
    {
        var results = new List<object>();
        var sw = new Stopwatch();

        var tokenFromConfig = _configuration["GhnSettings:Token"];

        using var client = _httpClientFactory.CreateClient();
        client.BaseAddress = new Uri(_ghnSettings.BaseUrl ?? "https://dev-online-gateway.ghn.vn/shiip/public-api/v2/");
        client.DefaultRequestHeaders.Add("Token", tokenFromConfig);

        // Test 1: Province
        sw.Restart();
        var provRes = await client.GetAsync("master-data/province");
        sw.Stop();
        results.Add(new { 
            Endpoint = "/master-data/province", 
            StatusCode = (int)provRes.StatusCode, 
            TimeMs = sw.ElapsedMilliseconds,
            Success = provRes.IsSuccessStatusCode,
            Response = await provRes.Content.ReadAsStringAsync()
        });

        // Test 2: District (Using ProvinceId = 201 for Hanoi)
        sw.Restart();
        var distBody = JsonContent.Create(new { province_id = 201 });
        var distRes = await client.PostAsync("master-data/district", distBody);
        sw.Stop();
        results.Add(new { 
            Endpoint = "/master-data/district", 
            StatusCode = (int)distRes.StatusCode, 
            TimeMs = sw.ElapsedMilliseconds,
            Success = distRes.IsSuccessStatusCode,
            Response = await distRes.Content.ReadAsStringAsync()
        });

        // Test 3: Ward (Using DistrictId = 3440 for Nam Tu Liem)
        sw.Restart();
        var wardBody = JsonContent.Create(new { district_id = 3440 });
        var wardRes = await client.PostAsync("master-data/ward", wardBody);
        sw.Stop();
        results.Add(new { 
            Endpoint = "/master-data/ward", 
            StatusCode = (int)wardRes.StatusCode, 
            TimeMs = sw.ElapsedMilliseconds,
            Success = wardRes.IsSuccessStatusCode,
            Response = await wardRes.Content.ReadAsStringAsync()
        });

        return Ok(new { 
            ConfiguredToken = tokenFromConfig,
            OptionsToken = _ghnSettings.Token,
            ShopId = _ghnSettings.ShopId,
            Tests = results 
        });
    }
}
