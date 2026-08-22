namespace ClothingStore.Models.ViewModels;

public class ChatRequest
{
    public string Message { get; set; } = string.Empty;
    public int? ProductId { get; set; }
    public string Mode { get; set; } = "ai";
}

public class ChatResponse
{
    public bool Success { get; set; }
    public string Reply { get; set; } = string.Empty;
}
