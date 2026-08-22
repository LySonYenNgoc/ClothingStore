using ClothingStore.Data;
using ClothingStore.Models.Configurations;
using ClothingStore.Repositories;
using ClothingStore.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Polly;
using Polly.Extensions.Http;
using Microsoft.AspNetCore.RateLimiting;
using ClothingStore.Services.Payment;
using Azure.Identity;
using Serilog;
using Prometheus;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Features;

// ── SERILOG BOOTSTRAP ─────────────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // ── Kestrel Limits (Security) ──────────────────────────────────
    builder.WebHost.ConfigureKestrel(serverOptions =>
    {
        serverOptions.Limits.MaxRequestBodySize = 10 * 1024 * 1024; // 10 MB
    });

    // ── Form/Multipart Limits (Security) ──────────────────────────
    builder.Services.Configure<FormOptions>(options =>
    {
        options.MultipartBodyLengthLimit = 10 * 1024 * 1024; // 10 MB
    });

    // Configure Serilog
    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.File("Logs/log-.txt", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 30));

// ── Configuration Priority: appsettings -> User Secrets -> Key Vault -> Environment Variables
var keyVaultUri = builder.Configuration["KeyVaultUri"];
if (!string.IsNullOrEmpty(keyVaultUri))
{
    builder.Configuration.AddAzureKeyVault(
        new Uri(keyVaultUri),
        new DefaultAzureCredential());
        
    // Re-add Environment Variables to ensure they take highest precedence
    builder.Configuration.AddEnvironmentVariables();
}

// ── Health Checks ─────────────────────────────────────────────
var healthChecks = builder.Services.AddHealthChecks()
    .AddDbContextCheck<StoreDbContext>("Database", tags: new[] { "ready" });

if (!builder.Environment.IsDevelopment())
{
    healthChecks.AddRedis(builder.Configuration["Redis:ConnectionString"] ?? "redis:6379", name: "Redis", tags: new[] { "ready" });
}

// ── Distributed Cache ─────────────────────────────────────────
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddDistributedMemoryCache();
}
else
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = builder.Configuration["Redis:ConnectionString"] ?? "redis:6379";
    });
}

// ── Application Insights ──────────────────────────────────────
var appInsights = builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"];
if (!string.IsNullOrEmpty(appInsights))
{
    builder.Services.AddApplicationInsightsTelemetry(options =>
    {
        options.ConnectionString = appInsights;
    });
}

// ── SERVICES ───────────────────────────────────────────────────────
builder.Services.AddControllersWithViews();
builder.Services.AddMemoryCache();

// ── Security & Options ─────────────────────────────────────────
builder.Services.Configure<ClothingStore.Models.Security.SecurityOptions>(
    builder.Configuration.GetSection("SecurityOptions"));
builder.Services.Configure<ClothingStore.Models.Configurations.GhnSettings>(
    builder.Configuration.GetSection("GhnSettings"));

// ── Localization (Date Format) ─────────────────────────────────
var defaultCulture = new System.Globalization.CultureInfo("vi-VN");
defaultCulture.DateTimeFormat.ShortDatePattern = "dd/MM/yyyy";
defaultCulture.DateTimeFormat.DateSeparator = "/";
defaultCulture.DateTimeFormat.LongTimePattern = "ss:mm:HH";
defaultCulture.DateTimeFormat.ShortTimePattern = "ss:mm:HH";
defaultCulture.DateTimeFormat.TimeSeparator = ":";
var localizationOptions = new Microsoft.AspNetCore.Builder.RequestLocalizationOptions
{
    DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(defaultCulture),
    SupportedCultures = new[] { defaultCulture },
    SupportedUICultures = new[] { defaultCulture }
};

// ── Database ──────────────────────────────────────────────────
builder.Services.AddDbContext<StoreDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ── Session (for guest cart) ──────────────────────────────────
builder.Services.AddHttpContextAccessor();
builder.Services.AddSession(options =>
{
    options.Cookie.Name     = ".ClothingStore.Cart";
    options.IdleTimeout     = TimeSpan.FromDays(14);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.MaxAge   = TimeSpan.FromDays(14);
});

// ── [BUG-03 FIX] Cookie Authentication ───────────────────────
builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    })
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
    {
        options.LoginPath        = "/Account/Login";
        options.LogoutPath       = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan   = TimeSpan.FromDays(30);
        options.SlidingExpiration = true;
        options.Cookie.Name      = ".ClothingStore.Auth";
        options.Cookie.HttpOnly  = true;
        options.Cookie.SecurePolicy = Microsoft.AspNetCore.Http.CookieSecurePolicy.SameAsRequest;
    })
    .AddCookie("ExternalCookie")
    .AddGoogle(options =>
    {
        options.SignInScheme = "ExternalCookie";
        options.ClientId = builder.Configuration["Authentication:Google:ClientId"] ?? "placeholder";
        options.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"] ?? "placeholder";
        
        // Force Google to always ask the user to select an account
        options.Events.OnRedirectToAuthorizationEndpoint = context =>
        {
            context.Response.Redirect(context.RedirectUri + "&prompt=select_account");
            return Task.CompletedTask;
        };
    })
    .AddFacebook(options =>
    {
        options.SignInScheme = "ExternalCookie";
        options.AppId = builder.Configuration["Authentication:Facebook:AppId"] ?? "placeholder";
        options.AppSecret = builder.Configuration["Authentication:Facebook:AppSecret"] ?? "placeholder";
    });

builder.Services.AddAuthorization();

// ── Repositories ──────────────────────────────────────────────
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<ICartRepository, CartRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IAccountRepository, AccountRepository>();
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();

// ── Services ──────────────────────────────────────────────────
builder.Services.AddScoped<ISystemSettingService, SystemSettingService>();
builder.Services.AddScoped<ICurrentCustomerService, CurrentCustomerService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<ICheckoutService, CheckoutService>();
builder.Services.AddScoped<IInventoryReservationService, InventoryReservationService>();
builder.Services.AddScoped<ICouponService, CouponService>();
builder.Services.AddScoped<IDiscountProgramService, DiscountProgramService>();
builder.Services.AddScoped<IAdminProductService, AdminProductService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<ICustomerAccountService, CustomerAccountService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IPermissionService, PermissionService>();
builder.Services.AddScoped<IShipperService, ShipperService>();
builder.Services.AddScoped<IAddressService, AddressService>();
builder.Services.AddScoped<IAddressRecommendationService, AddressRecommendationService>();
builder.Services.AddScoped<IRecommendationEventService, RecommendationEventService>();
builder.Services.AddScoped<IProductRecommendationService, ProductRecommendationService>();
builder.Services.AddScoped<IHomeFeaturedCollectionService, HomeFeaturedCollectionService>();
builder.Services.AddScoped<IAprioriRecommendationService, AprioriRecommendationService>();
builder.Services.AddScoped<ISearchRankingService, SearchRankingService>();
builder.Services.AddScoped<GeminiChatbotService>();
builder.Services.AddSingleton<IDateTimeService, DateTimeService>();

// ── GHN Integration (Epic E.1.1) ──────────────────────────────
builder.Services.AddScoped<ClothingStore.Services.Shipping.GHN.IGhnShopValidationService, ClothingStore.Services.Shipping.GHN.GhnShopValidationService>();

builder.Services.AddHttpClient("GHN", (serviceProvider, client) =>
{
    var ghnSettings = serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<ClothingStore.Models.Configurations.GhnSettings>>().Value;
    client.BaseAddress = new Uri(ghnSettings.BaseUrl ?? "https://online-gateway.ghn.vn/shiip/public-api/");
    if (!string.IsNullOrEmpty(ghnSettings.Token) && ghnSettings.Token != "__PLACEHOLDER__")
    {
        client.DefaultRequestHeaders.Add("Token", ghnSettings.Token);
    }
})
.AddTransientHttpErrorPolicy(policyBuilder =>
    policyBuilder.WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt))))
.AddTransientHttpErrorPolicy(policyBuilder =>
    policyBuilder.CircuitBreakerAsync(5, TimeSpan.FromSeconds(30)));

// ── Payment Gateway (Epic D.3.2) ──────────────────────────────
builder.Services.AddScoped<IPaymentGatewayValidator, ClothingStore.Services.Payment.VNPayValidator>();
builder.Services.AddScoped<IPaymentGatewayValidator, ClothingStore.Services.Payment.MomoValidator>();
builder.Services.AddScoped<ClothingStore.Services.Payment.IPaymentCallbackService, ClothingStore.Services.Payment.PaymentCallbackService>();
builder.Services.AddScoped<ClothingStore.Services.Payment.IPaymentUrlService, ClothingStore.Services.Payment.PaymentUrlService>();

// ── Epic D.1 & D.2: Shipping & Reliability ────────────────────
var timeoutPolicy = Policy.TimeoutAsync<HttpResponseMessage>(30);
var retryPolicy = HttpPolicyExtensions
    .HandleTransientHttpError()
    .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt - 1)));
var circuitBreakerPolicy = HttpPolicyExtensions
    .HandleTransientHttpError()
    .CircuitBreakerAsync(5, TimeSpan.FromSeconds(30));

builder.Services.AddHttpClient<ClothingStore.Services.Shipping.GhnShippingProvider>()
    .AddPolicyHandler(retryPolicy)
    .AddPolicyHandler(circuitBreakerPolicy)
    .AddPolicyHandler(timeoutPolicy);
    
// Configure Settings
builder.Services.Configure<ClothingStore.Models.Configurations.ShippingSettings>(
    builder.Configuration.GetSection("ShippingSettings"));

builder.Services.AddSingleton<ClothingStore.Services.Shipping.DemoFailureService>();
builder.Services.AddScoped<ClothingStore.Services.Shipping.MockWebhookGeneratorService>();
builder.Services.AddHttpClient(); // Needed by MockWebhookGeneratorService

builder.Services.AddHttpClient<ClothingStore.Services.Shipping.GhnShippingFeeService>()
    .AddPolicyHandler(retryPolicy)
    .AddPolicyHandler(circuitBreakerPolicy)
    .AddPolicyHandler(timeoutPolicy);

builder.Services.AddHttpClient<ClothingStore.Services.Shipping.GhnMasterDataService>()
    .AddPolicyHandler(retryPolicy)
    .AddPolicyHandler(circuitBreakerPolicy);

builder.Services.AddScoped<ClothingStore.Services.Shipping.IGhnMasterDataService>(sp => 
    sp.GetRequiredService<ClothingStore.Services.Shipping.GhnMasterDataService>());

var mode = builder.Configuration.GetValue<string>("ShippingSettings:Mode") ?? "Mock";

if (mode == "Mock")
{
    builder.Services.AddScoped<ClothingStore.Services.Shipping.IShippingProvider, ClothingStore.Services.Shipping.MockShippingProvider>();
    builder.Services.AddScoped<ClothingStore.Services.Shipping.IShippingFeeService, ClothingStore.Services.Shipping.MockShippingFeeService>();
}
else
{
    builder.Services.AddScoped<ClothingStore.Services.Shipping.IShippingProvider>(sp => sp.GetRequiredService<ClothingStore.Services.Shipping.GhnShippingProvider>());
    builder.Services.AddScoped<ClothingStore.Services.Shipping.IShippingFeeService>(sp => sp.GetRequiredService<ClothingStore.Services.Shipping.GhnShippingFeeService>());
}

builder.Services.AddScoped<ClothingStore.Services.Shipping.IShipmentService, ClothingStore.Services.Shipping.ShipmentService>();
builder.Services.AddScoped<ClothingStore.Services.Shipping.IShippingFeeService, ClothingStore.Services.Shipping.InternalShippingFeeService>();
builder.Services.AddScoped<ClothingStore.Services.Shipping.IWebhookValidator, ClothingStore.Services.Shipping.GhnWebhookValidator>();

// ── Rate Limiting (Epic D.2.3) ───────────────────────────────
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    
    var webhookLimit = builder.Configuration.GetValue<int>("RateLimiting:Webhook:PermitLimit", 100);
    var webhookWindow = builder.Configuration.GetValue<int>("RateLimiting:Webhook:WindowSeconds", 10);
    options.AddFixedWindowLimiter("WebhookLimiter", opt =>
    {
        opt.PermitLimit = webhookLimit;
        opt.Window = TimeSpan.FromSeconds(webhookWindow);
        opt.QueueProcessingOrder = System.Threading.RateLimiting.QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 0;
    });

    var adminRetryLimit = builder.Configuration.GetValue<int>("RateLimiting:AdminRetryShipment:PermitLimit", 5);
    var adminRetryWindow = builder.Configuration.GetValue<int>("RateLimiting:AdminRetryShipment:WindowSeconds", 60);
    options.AddFixedWindowLimiter("AdminRetryShipment", opt =>
    {
        opt.PermitLimit = adminRetryLimit;
        opt.Window = TimeSpan.FromSeconds(adminRetryWindow);
        opt.QueueProcessingOrder = System.Threading.RateLimiting.QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 0;
    });

    options.AddFixedWindowLimiter("PaymentCallback", opt =>
    {
        opt.PermitLimit = 100;
        opt.Window = TimeSpan.FromSeconds(10);
        opt.QueueProcessingOrder = System.Threading.RateLimiting.QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 0;
    });
});

builder.Services.AddHttpClient();
builder.Services.AddSingleton(System.Threading.Channels.Channel.CreateUnbounded<ClothingStore.Models.Entities.SystemAlert>());
builder.Services.AddSingleton<ClothingStore.Services.Alerts.INotificationService, ClothingStore.Services.Alerts.WebhookNotificationService>();
builder.Services.AddSingleton(System.Threading.Channels.Channel.CreateUnbounded<ClothingStore.Models.Webhooks.GhnWebhookPayload>());
builder.Services.AddSingleton(sp => sp.GetRequiredService<System.Threading.Channels.Channel<ClothingStore.Models.Webhooks.GhnWebhookPayload>>().Reader);
builder.Services.AddSingleton(sp => sp.GetRequiredService<System.Threading.Channels.Channel<ClothingStore.Models.Webhooks.GhnWebhookPayload>>().Writer);

builder.Services.AddHostedService<ClothingStore.BackgroundServices.NotificationDispatcherService>();
builder.Services.AddHostedService<ClothingStore.BackgroundServices.SearchLogCleanupService>();
builder.Services.AddHostedService<ClothingStore.BackgroundServices.SystemHealthMonitorService>();
builder.Services.AddHostedService<ClothingStore.BackgroundServices.WebhookRecoveryService>();
builder.Services.AddHostedService<ClothingStore.BackgroundServices.ShipmentTrackingSyncService>();
builder.Services.AddHostedService<ClothingStore.BackgroundServices.MockShipmentLifecycleService>();
builder.Services.AddHostedService<ClothingStore.BackgroundServices.InventoryReservationCleanupService>();
builder.Services.AddHostedService<ClothingStore.BackgroundServices.ShipmentOutboxProcessor>();
builder.Services.AddHostedService<ClothingStore.BackgroundServices.GhnWebhookBackgroundService>();
builder.Services.AddSingleton<ClothingStore.BackgroundServices.PaymentReconciliationService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<ClothingStore.BackgroundServices.PaymentReconciliationService>());

var app = builder.Build();

app.UseMetricServer(); // Exposes /metrics
app.UseHttpMetrics();  // Captures HTTP request metrics

app.UseRequestLocalization(localizationOptions);

// Seed data
await ClothingStore.Data.TestAccountSeeder.SeedAsync(app.Services);

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<StoreDbContext>();
    var env = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
    await ClothingStore.Data.AddressSeeder.SeedAsync(dbContext, env);
    var productAssetSeedResult = await ClothingStore.Data.ProductAssetSeeder.SeedAsync(dbContext, env);
    app.Logger.LogInformation(
        "Product asset seed scanned {ScannedCategories} categories, {ScannedProducts} products, {ScannedImages} images. Added {AddedCategories} categories, {AddedProducts} products, {AddedColors} colors, {AddedSizes} sizes, {AddedVariants} variants, {AddedImages} image rows, copied {CopiedImages} files.",
        productAssetSeedResult.ScannedCategories,
        productAssetSeedResult.ScannedProducts,
        productAssetSeedResult.ScannedImages,
        productAssetSeedResult.AddedCategories,
        productAssetSeedResult.AddedProducts,
        productAssetSeedResult.AddedColors,
        productAssetSeedResult.AddedSizes,
        productAssetSeedResult.AddedVariants,
        productAssetSeedResult.AddedImages,
        productAssetSeedResult.CopiedImages);
}

// ── Pipeline ──────────────────────────────────────────────────
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseMiddleware<ClothingStore.Middleware.SecurityHeadersMiddleware>();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter(); // Added for Rate Limiting Epic D.2.3
app.UseSession();

// [BUG-03 FIX] Authentication MUST come before Authorization
app.UseAuthentication();
app.UseAuthorization();

// ── Permission Middleware ─────────────────────────────────────
app.UseMiddleware<ClothingStore.Middleware.PermissionMiddleware>();

// ── Routes ────────────────────────────────────────────────────
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// ── Health Check Endpoints ────────────────────────────────────
app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => false // Process only
});

app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var result = JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            database = report.Entries.ContainsKey("Database") ? report.Entries["Database"].Status.ToString() : "Unknown",
            redis = report.Entries.ContainsKey("Redis") ? report.Entries["Redis"].Status.ToString() : "Unknown",
            backgroundServices = "Healthy",
            timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
        });
        await context.Response.WriteAsync(result);
    }
});

// ── Phase 0: GHN Shop Validation (Epic E.1.1) ─────────────────
using (var scope = app.Services.CreateScope())
{
    var shopValidator = scope.ServiceProvider.GetRequiredService<ClothingStore.Services.Shipping.GHN.IGhnShopValidationService>();
    await shopValidator.ValidateAndSetDefaultShopAsync();
}

app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

