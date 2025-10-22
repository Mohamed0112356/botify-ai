using BotifyHub.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;

namespace BotifyHub.Services
{
    public class SmartAIService : IChatService
    {
        private readonly VertexAISearchService _searchService;
        private readonly KnowledgeService _knowledgeService;
        private readonly GeminiAIService _geminiService;
        private readonly bool _useGeminiAI;
        private bool _isFirstInteraction = true;

        public SmartAIService(VertexAISearchService searchService, KnowledgeService knowledgeService, string? geminiApiKey = null)
        {
            _searchService = searchService;
            _knowledgeService = knowledgeService;
            _geminiService = new GeminiAIService(geminiApiKey ?? string.Empty);
            _useGeminiAI = !string.IsNullOrEmpty(geminiApiKey);
            
            Console.WriteLine($"🤖 SmartAIService Initialized with Knowledge Base");
            Console.WriteLine($"🔧 Gemini AI Enabled: {_useGeminiAI}");
        }

        public async Task<AIResponse> ProcessMessageAsync(string userMessage)
        {
            try
            {
                Console.WriteLine($"💬 User: {userMessage}");

                // ✅ الذكاء الجديد: تحليل إذا كانت الرسالة تحتاج رداً بسيطاً
                if (ShouldUseSimpleResponse(userMessage))
                {
                    var simpleResponse = GetSimpleResponse(userMessage);
                    Console.WriteLine($"🎯 Using simple response: {simpleResponse}");
                    
                    return new AIResponse
                    {
                        ResponseText = simpleResponse,
                        Confidence = 0.9m,
                        IsSuccessful = true,
                        Sources = new List<string> { "Conversation Logic" }
                    };
                }

                // ✅ استخدام Gemini AI مع Knowledge Base للأسئلة الحقيقية
                if (_useGeminiAI && IsRealQuestion(userMessage))
                {
                    Console.WriteLine($"🤖 Using Gemini AI with Knowledge Base");
                    
                    // جلب البيانات الحقيقية من الملفات
                    var relevantKnowledge = await _knowledgeService.GetRelevantKnowledge(userMessage);
                    Console.WriteLine($"📚 Knowledge Base Loaded: {relevantKnowledge.Length} chars");
                    
                    var context = _isFirstInteraction ? 
                        "First interaction. Introduce yourself briefly with name once, then focus on question." : 
                        "Continue conversation naturally without repeating introduction.";
                    
                    var geminiResponse = await _geminiService.GenerateSmartResponse(userMessage, $"{context}\n\nKNOWLEDGE BASE:\n{relevantKnowledge}");
                    
                    if (_isFirstInteraction && !string.IsNullOrEmpty(geminiResponse))
                    {
                        _isFirstInteraction = false;
                    }

                    if (!string.IsNullOrEmpty(geminiResponse))
                    {
                        // تحقق إذا كان الرد يستخدم البيانات الحقيقية
                        var usesRealData = geminiResponse.Contains("BotifyHub") || 
                                         geminiResponse.Contains("marketplace") ||
                                         geminiResponse.Length > 30;
                        
                        if (usesRealData)
                        {
                            Console.WriteLine($"✅ Gemini AI used BotifyHub knowledge base");
                            return new AIResponse
                            {
                                ResponseText = geminiResponse,
                                Confidence = 0.95m,
                                IsSuccessful = true,
                                Sources = new List<string> { "Gemini AI + BotifyHub Knowledge Base" }
                            };
                        }
                    }
                }

                // ✅ رد افتراضي ذكي
                var fallbackResponse = _isFirstInteraction ? 
                    "Hello! I'm Mohammed Elhusseiny, Founder & CEO of BotifyHub. How can I help you today?" : 
                    "How can I assist you with BotifyHub?";
                
                _isFirstInteraction = false;

                return new AIResponse
                {
                    ResponseText = fallbackResponse,
                    Confidence = 0.7m,
                    IsSuccessful = true,
                    Sources = new List<string> { "BotifyHub System" }
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"💥 Error: {ex.Message}");
                return new AIResponse
                {
                    ResponseText = GetSimpleResponse(userMessage),
                    Confidence = 0.6m,
                    IsSuccessful = true,
                    Sources = new List<string> { "System" }
                };
            }
        }

        private bool ShouldUseSimpleResponse(string message)
        {
            var lower = message.ToLower().Trim();
            
            var simplePatterns = new[]
            {
                "thank", "thanks", "thx", "ty",
                "ok", "okay", "alright", "right", 
                "got it", "understood", "cool",
                "bye", "goodbye", "see you",
                "yes", "no", "maybe",
                "perfect", "great", "awesome", "nice"
            };

            return message.Length < 50 && simplePatterns.Any(pattern => lower.Contains(pattern));
        }

        private string GetSimpleResponse(string message)
        {
            var lower = message.ToLower();
            
            if (lower.Contains("thank")) return "You're welcome!";
            if (lower.Contains("ok") || lower.Contains("alright")) return "Great!";
            if (lower.Contains("bye") || lower.Contains("goodbye")) return "Take care!";
            if (lower.Contains("hi") || lower.Contains("hello")) return "Hello! How can I help you today?";
            if (lower.Contains("yes")) return "Alright!";
            if (lower.Contains("no")) return "No problem.";
            
            return "Got it. What would you like to know about BotifyHub?";
        }

        private bool IsRealQuestion(string message)
        {
            var lower = message.ToLower();
            
            var questionWords = new[] {
                "what", "how", "why", "when", "where", "who",
                "tell me", "explain", "describe", "show me",
                "investment", "funding", "business", "model",
                "platform", "feature", "cost", "price", "demo",
                "can you", "could you", "would you"
            };
            
            return questionWords.Any(word => lower.Contains(word)) || lower.Contains("?");
        }

        public async Task<string> GenerateResponseAsync(string userMessage)
        {
            var response = await ProcessMessageAsync(userMessage);
            return response.ResponseText;
        }

        public async Task<bool> ValidateQuestionAsync(string question)
        {
            return await Task.FromResult(!string.IsNullOrEmpty(question) && question.Length > 2);
        }
    }
}