using BotifyHub.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BotifyHub.Services
{
    public class ChatService : IChatService
    {
        private readonly SmartAIService _smartAIService;
        
        public ChatService(SmartAIService smartAIService)
        {
            _smartAIService = smartAIService;
        }

        public async Task<AIResponse> ProcessMessageAsync(string message)
        {
            try
            {
                Console.WriteLine($"💬 User asked: {message}");
                
                // ✅ التصحيح: استخدام ProcessMessageAsync بدلاً من ProcessWithAIAsync
                var smartResponse = await _smartAIService.ProcessMessageAsync(message);
                
                Console.WriteLine($"🤖 SmartAI Confidence: {smartResponse.Confidence}, Successful: {smartResponse.IsSuccessful}");
                
                // 2. إذا كانت النتيجة جيدة (ثقة عالية)، استخدمها مباشرة
                if (smartResponse.IsSuccessful && smartResponse.Confidence >= 0.4m)
                {
                    Console.WriteLine($"✅ Using Smart AI result");
                    return smartResponse;
                }

                // 3. إذا كانت الثقة منخفضة، أضف تحسينات على الرد
                if (smartResponse.IsSuccessful && smartResponse.Confidence < 0.4m)
                {
                    var improvedResponse = ImproveResponse(smartResponse.ResponseText, message);
                    return new AIResponse
                    {
                        ResponseText = improvedResponse,
                        Confidence = 0.6m,
                        IsSuccessful = true,
                        Sources = new List<string> { "BotifyHub Knowledge Base", "AI Enhanced" }
                    };
                }

                // 4. فقط إذا فشل الذكاء الاصطناعي تماماً، استخدم الردود المبرمجة
                Console.WriteLine("🔄 Falling back to predefined responses");
                var fallbackResponse = await GenerateSmartFallbackAsync(message);
                return new AIResponse
                {
                    ResponseText = fallbackResponse,
                    Confidence = 0.7m,
                    IsSuccessful = true,
                    Sources = new List<string> { "BotifyHub Platform Knowledge" }
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"💥 ChatService Error: {ex.Message}");
                return new AIResponse
                {
                    ResponseText = "I'm currently optimizing my AI capabilities. Please try again with a specific question about BotifyHub features or investment strategies.",
                    Confidence = 0.5m,
                    IsSuccessful = true
                };
            }
        }

        private string ImproveResponse(string originalResponse, string userMessage)
        {
            var lowerMessage = userMessage.ToLower();
            
            if (lowerMessage.Contains("why") && lowerMessage.Contains("botifyhub"))
            {
                return $"{originalResponse}\n\n🚀 **Why Choose BotifyHub?**\n" +
                       "• AI-powered investment insights\n" +
                       "• Real-time market analysis\n" + 
                       "• Automated portfolio management\n" +
                       "• Advanced risk assessment tools\n" +
                       "• Suitable for all experience levels";
            }
            
            if (lowerMessage.Contains("how") && originalResponse.Length < 100)
            {
                return $"{originalResponse}\n\n💡 **How It Works:**\n" +
                       "Our AI analyzes market data, assesses risks, and provides personalized " +
                       "investment recommendations based on your goals and risk tolerance.";
            }
            
            return originalResponse;
        }

        public async Task<string> GenerateResponseAsync(string userMessage)
        {
            var response = await ProcessMessageAsync(userMessage);
            return response.ResponseText;
        }

        private async Task<string> GenerateSmartFallbackAsync(string userMessage)
        {
            await Task.Delay(100);
            
            var lowerMessage = userMessage.ToLower();

            // تحليل نية السؤال
            var isGreeting = lowerMessage.Contains("hello") || lowerMessage.Contains("hi") || 
                           lowerMessage.Contains("مرحبا") || lowerMessage.Contains("اهلا");
            
            var isAboutBotifyHub = lowerMessage.Contains("botifyhub") || lowerMessage.Contains("بوتيفاي");
            var isQuestion = lowerMessage.Contains("what") || lowerMessage.Contains("how") || 
                           lowerMessage.Contains("why") || lowerMessage.Contains("?");
            var isInvestment = lowerMessage.Contains("investment") || lowerMessage.Contains("invest") || 
                             lowerMessage.Contains("استثمار") || lowerMessage.Contains("سوق");

            // إجابات ذكية بناءً على نية السؤال
            if (isGreeting)
            {
                return "🎯 **Welcome to BotifyHub AI Assistant!** \n\nI can help you with:\n" +
                       "• 🤖 BotifyHub platform features\n" + 
                       "• 📈 Investment strategies\n" +
                       "• 📊 Market analysis\n" +
                       "• 🛡️ Risk management\n" +
                       "• 💼 Portfolio optimization\n\n" +
                       "What would you like to know about?";
            }

            if (isAboutBotifyHub && isQuestion)
            {
                return "🤖 **BotifyHub - AI Investment Platform**\n\n" +
                       "BotifyHub is an intelligent investment platform that uses advanced AI to provide:\n\n" +
                       "✅ **AI-Powered Analytics**\n" +
                       "• Market trend predictions\n" +
                       "• Real-time investment insights\n" +
                       "• Sentiment analysis\n\n" +
                       "✅ **Portfolio Management**\n" + 
                       "• Automated rebalancing\n" +
                       "• Performance tracking\n" +
                       "• Diversification tools\n\n" +
                       "✅ **Risk Management**\n" +
                       "• Volatility analysis\n" +
                       "• Stop-loss automation\n" +
                       "• Portfolio stress testing\n\n" +
                       "Would you like details about any specific feature?";
            }

            if (isInvestment)
            {
                return "📈 **Investment Solutions**\n\n" +
                       "BotifyHub offers comprehensive investment tools:\n\n" +
                       "🔍 **Market Analysis**\n" +
                       "• Real-time stock screening\n" + 
                       "• Crypto market insights\n" +
                       "• Forex trading analytics\n\n" +
                       "💼 **Portfolio Tools**\n" +
                       "• AI-driven optimization\n" +
                       "• Risk assessment\n" +
                       "• Performance analytics\n\n" +
                       "🛡️ **Risk Management**\n" +
                       "• Drawdown protection\n" +
                       "• Volatility monitoring\n" +
                       "• Automated alerts\n\n" +
                       "What type of investment are you interested in?";
            }

            // رد افتراضي ذكي يشجع على التفاعل
            return "🤔 I understand you're asking about investment and BotifyHub.\n\n" +
                   "As your AI investment assistant, I can provide insights on:\n\n" +
                   "• **Platform Features** - Tools and capabilities\n" +
                   "• **Investment Strategies** - Approaches for different goals\n" + 
                   "• **Market Analysis** - Current trends and opportunities\n" +
                   "• **Risk Management** - Protecting your investments\n\n" +
                   "Could you tell me more specifically what you'd like to know?";
        }

        public async Task<bool> ValidateQuestionAsync(string question)
        {
            await Task.Delay(50);
            
            if (string.IsNullOrWhiteSpace(question) || question.Length < 2)
                return false;

            var lowerQuestion = question.ToLower();
            
            // كلمات مفتاحية أوسع للاستثمار والتمويل
            var keywords = new List<string>
            {
                // BotifyHub
                "botifyhub", "بوتيفاي", "منصة", "platform", "feature",
                
                // استثمار
                "investment", "invest", "stock", "market", "portfolio", 
                "financial", "money", "profit", "return", "risk",
                "business", "startup", "funding", "capital", "revenue",
                "استثمار", "سوق", "محفظة", "مال", "ربح", "مخاطرة",
                
                // أسئلة عامة
                "what", "how", "why", "when", "where", "which",
                "ماذا", "كيف", "لماذا", "متى", "أين"
            };
            
            return keywords.Any(keyword => lowerQuestion.Contains(keyword));
        }
    }
}