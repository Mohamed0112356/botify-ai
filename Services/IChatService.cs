using BotifyHub.Models;
using System.Threading.Tasks;

namespace BotifyHub.Services
{
    public interface IChatService
    {
        Task<AIResponse> ProcessMessageAsync(string message);
        Task<string> GenerateResponseAsync(string userMessage);
        Task<bool> ValidateQuestionAsync(string question);
    }
}
