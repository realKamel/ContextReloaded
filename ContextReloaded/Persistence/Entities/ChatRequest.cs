namespace ContextReloaded.Persistence.Entities;

public class ChatRequest
{
    public string Question { get; set; } = string.Empty;
    public List<ChatMessage> History { get; set; } = new();
}