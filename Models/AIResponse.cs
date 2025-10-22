using System.Collections.Generic;

namespace BotifyHub.Models
{
    public class AIResponse
    {
        public string ResponseText { get; set; } = string.Empty;
        public decimal Confidence { get; set; }
        public List<string> Sources { get; set; } = new List<string>();
        public bool IsSuccessful { get; set; } = true;
        public string? ErrorMessage { get; set; }
    }
}
