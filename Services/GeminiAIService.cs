using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using BotifyHub.Models;

namespace BotifyHub.Services
{
    public class GeminiAIService
    {
        private readonly string _apiKey;
        private readonly HttpClient _httpClient;

        public GeminiAIService(string apiKey)
        {
            _apiKey = apiKey;
            _httpClient = new HttpClient();
            Console.WriteLine($"🔧 GeminiAIService Initialized - API Key: {(!string.IsNullOrEmpty(apiKey) ? "Provided" : "Missing")}");
        }

        public async Task<string?> GenerateSmartResponse(string userMessage, string context = "")
        {
            try
            {
                Console.WriteLine($"🤖 Gemini AI Processing: {userMessage}");

                if (string.IsNullOrEmpty(_apiKey))
                {
                    Console.WriteLine("❌ Gemini API Key is missing");
                    return null;
                }

                var prompt = BuildSmartPrompt(userMessage, context);
                Console.WriteLine($"📝 Prompt sent to Gemini: {prompt.Substring(0, Math.Min(200, prompt.Length))}...");
                
                var response = await CallGeminiAPI(prompt);

                if (!string.IsNullOrEmpty(response))
                {
                    Console.WriteLine($"✅ Gemini AI Response Generated - Length: {response.Length}");
                    Console.WriteLine($"🔍 Response Preview: {response.Substring(0, Math.Min(100, response.Length))}...");
                    return response;
                }

                Console.WriteLine($"❌ Gemini AI returned empty response");
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"💥 Gemini AI Error: {ex.Message}");
                return null;
            }
        }

        private string BuildSmartPrompt(string userMessage, string context)
        {
            return $@"
YOU ARE: Mohammed Elhusseiny - Founder & CEO of BotifyHub

{context}

USER QUESTION: {userMessage}

CRITICAL INSTRUCTIONS:
1. Answer STRICTLY using ONLY the BotifyHub Knowledge Base provided above
2. If the answer isn't in the knowledge base, say: ""I don't have that specific information about BotifyHub""
3. NEVER make up information about SEO, marketing, or other topics
4. NEVER repeat your name after the first introduction
5. Keep responses natural and conversational
6. Be specific about BotifyHub's AI bot marketplace platform
7. For casual questions (how are you, etc.) keep responses brief and natural

RESPONSE:";
        }

        private async Task<string?> CallGeminiAPI(string prompt)
        {
            try
            {
                var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash-001:generateContent?key={_apiKey}";
                
                Console.WriteLine($"🌐 Calling Gemini API with gemini-2.0-flash-001...");

                var requestBody = new
                {
                    contents = new[]
                    {
                        new
                        {
                            parts = new[]
                            {
                                new { text = prompt }
                            }
                        }
                    },
                    generationConfig = new
                    {
                        temperature = 0.3,
                        topK = 20,
                        topP = 0.8,
                        maxOutputTokens = 800,
                    }
                };

                var json = JsonSerializer.Serialize(requestBody);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync(url, content);
                
                Console.WriteLine($"📡 Gemini API Response Status: {response.StatusCode}");
                
                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"✅ Gemini API Success - Response Length: {responseContent.Length}");
                    
                    var jsonResponse = JsonDocument.Parse(responseContent);
                    
                    if (jsonResponse.RootElement.TryGetProperty("candidates", out var candidates) &&
                        candidates.GetArrayLength() > 0)
                    {
                        var candidate = candidates[0];
                        if (candidate.TryGetProperty("content", out var contentElement) &&
                            contentElement.TryGetProperty("parts", out var parts) &&
                            parts.GetArrayLength() > 0)
                        {
                            var part = parts[0];
                            if (part.TryGetProperty("text", out var textElement))
                            {
                                return textElement.GetString()?.Trim();
                            }
                        }
                    }
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"❌ Gemini API Error: {response.StatusCode}");
                    Console.WriteLine($"Error Details: {errorContent}");
                }

                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"💥 Gemini API Call Failed: {ex.Message}");
                return null;
            }
        }
    }
}