namespace BotifyHub.Models
{
    public class ChatMessage
    {
        public string Id { get; set; } = System.Guid.NewGuid().ToString();
        public string Text { get; set; } = string.Empty;
        public bool IsUser { get; set; }
        public System.DateTime Timestamp { get; set; } = System.DateTime.Now;
        public string? ResponseId { get; set; }
    }
}
