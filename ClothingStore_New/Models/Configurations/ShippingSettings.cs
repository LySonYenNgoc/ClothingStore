namespace ClothingStore.Models.Configurations;

public class ShippingSettings
{
    public string Mode { get; set; } = "Mock"; // Mock, GHNSandbox, GHNProduction
    public int MockLifecycleIntervalSeconds { get; set; } = 30;
    public int DeadLetterBatchSize { get; set; } = 100;
    public int MaxDeadLetterRetry { get; set; } = 6;
}
