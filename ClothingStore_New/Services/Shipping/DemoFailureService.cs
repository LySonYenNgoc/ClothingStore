namespace ClothingStore.Services.Shipping;

public class DemoFailureService
{
    // Failure configurations 0-100%
    public int CreateShipmentFailurePercent { get; set; } = 0;
    public int TimeoutPercent { get; set; } = 0;
    public int InvalidWebhookSignaturePercent { get; set; } = 0;
    public int TrackingErrorPercent { get; set; } = 0;

    private readonly Random _random = new Random();

    public bool ShouldFail(int thresholdPercent)
    {
        if (thresholdPercent <= 0) return false;
        if (thresholdPercent >= 100) return true;
        
        return _random.Next(1, 101) <= thresholdPercent;
    }
}
