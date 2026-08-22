using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using ClothingStore.Models.Entities;
using Microsoft.Extensions.Caching.Memory;

namespace ClothingStore.BackgroundServices
{
    public class NotificationDispatcherService : BackgroundService
    {
        private readonly Channel<SystemAlert> _alertChannel;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly IMemoryCache _memoryCache;
        private readonly ILogger<NotificationDispatcherService> _logger;

        public NotificationDispatcherService(
            Channel<SystemAlert> alertChannel,
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            IMemoryCache memoryCache,
            ILogger<NotificationDispatcherService> logger)
        {
            _alertChannel = alertChannel;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _memoryCache = memoryCache;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("NotificationDispatcherService is starting.");

            await foreach (var alert in _alertChannel.Reader.ReadAllAsync(stoppingToken))
            {
                try
                {
                    // Debounce logic: 30 minutes cooldown based on Title
                    var cacheKey = $"AlertDebounce_{alert.Title}";
                    if (_memoryCache.TryGetValue(cacheKey, out _))
                    {
                        continue; // Skip, already alerted recently
                    }

                    _memoryCache.Set(cacheKey, true, TimeSpan.FromMinutes(30));

                    await DispatchToSlackAsync(alert, stoppingToken);
                    await DispatchToDiscordAsync(alert, stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to dispatch alert {Title}", alert.Title);
                }
            }
        }

        private async Task DispatchToSlackAsync(SystemAlert alert, CancellationToken stoppingToken)
        {
            var slackWebhookUrl = _configuration["Alerting:SlackWebhookUrl"];
            if (string.IsNullOrEmpty(slackWebhookUrl) || slackWebhookUrl == "__PLACEHOLDER__") return;

            var client = _httpClientFactory.CreateClient();
            var payload = new
            {
                text = $"🚨 *System Alert [{alert.Severity}]* 🚨\n*Title:* {alert.Title}\n*Message:* {alert.Message}"
            };

            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            
            var response = await client.PostAsync(slackWebhookUrl, content, stoppingToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Failed to send Slack alert. Status Code: {StatusCode}", response.StatusCode);
            }
        }

        private async Task DispatchToDiscordAsync(SystemAlert alert, CancellationToken stoppingToken)
        {
            var discordWebhookUrl = _configuration["Alerting:DiscordWebhookUrl"];
            if (string.IsNullOrEmpty(discordWebhookUrl) || discordWebhookUrl == "__PLACEHOLDER__") return;

            var client = _httpClientFactory.CreateClient();
            var payload = new
            {
                content = $"🚨 **System Alert [{alert.Severity}]** 🚨\n**Title:** {alert.Title}\n**Message:** {alert.Message}"
            };

            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            
            var response = await client.PostAsync(discordWebhookUrl, content, stoppingToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Failed to send Discord alert. Status Code: {StatusCode}", response.StatusCode);
            }
        }
    }
}
