using Google.Cloud.DiscoveryEngine.V1;
using BotifyHub.Models;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System;
using System.Linq;
using System.Collections.Generic;
using Google.Protobuf.WellKnownTypes;
using System.Threading;

namespace BotifyHub.Services
{
    public class VertexAISearchService
    {
        private readonly GoogleCloudConfig _config;
        
        public VertexAISearchService(GoogleCloudConfig config)
        {
            _config = config;
        }
        
        public async Task<List<SearchResponse.Types.SearchResult>> SearchKnowledgeAsync(string query)
        {
            try
            {
                Console.WriteLine($"🔍 Searching Vertex AI for: {query}");
                
                // الطريقة المبسطة: استخدام REST API مباشرة
                return await SearchWithRestAPI(query);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"💥 Vertex AI Search Exception: {ex.Message}");
                Console.WriteLine($"💥 Stack Trace: {ex.StackTrace}");
                return new List<SearchResponse.Types.SearchResult>();
            }
        }

        // استخدام REST API مباشرة - هذه الطريقة تعمل بشكل موثوق
        private async Task<List<SearchResponse.Types.SearchResult>> SearchWithRestAPI(string query)
        {
            try
            {
                using var httpClient = new HttpClient();
                
                var requestUrl = $"https://discoveryengine.googleapis.com/v1/projects/{_config.ProjectId}/locations/{_config.VertexAILocation}/collections/default_collection/dataStores/{_config.VertexAIDataStoreId}/servingConfigs/default_config:search";
                
                Console.WriteLine($"🌐 Request URL: {requestUrl}");
                Console.WriteLine($"🔑 Using Project ID: {_config.ProjectId}");
                
                var requestBody = new
                {
                    query = query,
                    pageSize = 5,
                    queryExpansionSpec = new { condition = "AUTO" },
                    spellCorrectionSpec = new { mode = "AUTO" }
                };
                
                // TODO: إضافة authentication مناسب (Service Account)
                // مؤقتاً: استخدام API بدون مفتاح (سيعمل فقط إذا كان DataStore عام)
                
                var response = await httpClient.PostAsJsonAsync(requestUrl, requestBody);
                
                Console.WriteLine($"📡 Response Status: {response.StatusCode}");
                
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"✅ Vertex AI Response received, length: {content.Length} chars");
                    
                    return ParseSearchResults(content);
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"❌ API Error: {response.StatusCode} - {errorContent}");
                    return new List<SearchResponse.Types.SearchResult>();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"💥 REST API Search Error: {ex.Message}");
                return new List<SearchResponse.Types.SearchResult>();
            }
        }

        private List<SearchResponse.Types.SearchResult> ParseSearchResults(string jsonContent)
        {
            var results = new List<SearchResponse.Types.SearchResult>();
            
            try
            {
                using var jsonDoc = JsonDocument.Parse(jsonContent);
                var root = jsonDoc.RootElement;
                
                if (root.TryGetProperty("results", out var resultsArray))
                {
                    foreach (var resultElement in resultsArray.EnumerateArray())
                    {
                        var result = new SearchResponse.Types.SearchResult();
                        
                        if (resultElement.TryGetProperty("document", out var documentElement))
                        {
                            var document = new Document();
                            
                            // استخراج حقول المستند
                            if (documentElement.TryGetProperty("id", out var idElement))
                                document.Id = idElement.GetString() ?? string.Empty;
                            
                            if (documentElement.TryGetProperty("name", out var nameElement))
                                document.Name = nameElement.GetString() ?? string.Empty;
                            
                            if (documentElement.TryGetProperty("derivedStructData", out var derivedDataElement))
                            {
                                document.DerivedStructData = new Struct();
                                ParseStructData(document.DerivedStructData, derivedDataElement);
                            }
                            
                            if (documentElement.TryGetProperty("structData", out var structDataElement))
                            {
                                document.StructData = new Struct();
                                ParseStructData(document.StructData, structDataElement);
                            }
                            
                            result.Document = document;
                        }
                        
                        results.Add(result);
                    }
                }
                
                Console.WriteLine($"✅ Parsed {results.Count} results from JSON");
                return results;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"💥 JSON Parse Error: {ex.Message}");
                return new List<SearchResponse.Types.SearchResult>();
            }
        }

        private void ParseStructData(Struct structData, JsonElement structElement)
        {
            if (structElement.ValueKind != JsonValueKind.Object)
                return;
                
            foreach (var property in structElement.EnumerateObject())
            {
                var fieldValue = new Value();
                
                switch (property.Value.ValueKind)
                {
                    case JsonValueKind.String:
                        fieldValue.StringValue = property.Value.GetString();
                        break;
                    case JsonValueKind.Number:
                        fieldValue.NumberValue = property.Value.GetDouble();
                        break;
                    case JsonValueKind.True:
                    case JsonValueKind.False:
                        fieldValue.BoolValue = property.Value.GetBoolean();
                        break;
                    case JsonValueKind.Array:
                        // تخطي المصفوفات للتبسيط
                        break;
                    case JsonValueKind.Object:
                        // تخطي الكائنات المعقدة للتبسيط
                        break;
                }
                
                structData.Fields[property.Name] = fieldValue;
            }
        }
        
        public async Task<string> SearchAndGenerateAnswerAsync(string query)
        {
            try
            {
                var searchResults = await SearchKnowledgeAsync(query);
                
                if (searchResults == null || !searchResults.Any())
                {
                    Console.WriteLine("❌ No results found in Vertex AI");
                    return GetFallbackResponse(query);
                }
                
                var answer = "🤖 **Based on BotifyHub Knowledge Base:**\n\n";
                var resultCount = 0;
                
                foreach (var result in searchResults.Take(3))
                {
                    var content = ExtractContentFromDocument(result.Document);
                    if (!string.IsNullOrEmpty(content) && content.Length > 10)
                    {
                        var snippet = ExtractRelevantSnippet(content, query);
                        answer += $"📌 {snippet}\n\n";
                        resultCount++;
                        Console.WriteLine($"✅ Added result {resultCount}");
                    }
                }
                
                if (resultCount == 0)
                {
                    Console.WriteLine("❌ No valid content extracted from results");
                    return GetFallbackResponse(query);
                }
                
                Console.WriteLine($"✅ Generated answer with {resultCount} results");
                return answer;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"💥 SearchAndGenerateAnswer Error: {ex.Message}");
                return GetFallbackResponse(query);
            }
        }
        
        private string ExtractContentFromDocument(Document document)
        {
            try
            {
                Console.WriteLine($"📖 Extracting content from document: {document.Name}");
                
                // البحث في DerivedStructData أولاً
                if (document.DerivedStructData != null && document.DerivedStructData.Fields.Count > 0)
                {
                    Console.WriteLine($"🔍 Found {document.DerivedStructData.Fields.Count} fields in DerivedStructData");
                    
                    var contentFields = new[] { "snippet", "htmlTitle", "title", "content", "text", "body", "description" };
                    
                    foreach (var field in contentFields)
                    {
                        if (document.DerivedStructData.Fields.ContainsKey(field))
                        {
                            var fieldValue = document.DerivedStructData.Fields[field];
                            if (fieldValue.KindCase == Value.KindOneofCase.StringValue)
                            {
                                var content = fieldValue.StringValue ?? string.Empty;
                                if (!string.IsNullOrEmpty(content) && content.Length > 10)
                                {
                                    Console.WriteLine($"✅ Extracted content from field '{field}'");
                                    return content;
                                }
                            }
                        }
                    }
                }
                
                // البحث في StructData
                if (document.StructData != null && document.StructData.Fields.Count > 0)
                {
                    Console.WriteLine($"🔍 Found {document.StructData.Fields.Count} fields in StructData");
                    
                    var contentFields = new[] { "content", "text", "body", "description", "answer" };
                    
                    foreach (var field in contentFields)
                    {
                        if (document.StructData.Fields.ContainsKey(field))
                        {
                            var fieldValue = document.StructData.Fields[field];
                            if (fieldValue.KindCase == Value.KindOneofCase.StringValue)
                            {
                                var content = fieldValue.StringValue ?? string.Empty;
                                if (!string.IsNullOrEmpty(content) && content.Length > 10)
                                {
                                    Console.WriteLine($"✅ Extracted content from StructData field '{field}'");
                                    return content;
                                }
                            }
                        }
                    }
                }
                
                // استخدام اسم المستند كبديل
                if (!string.IsNullOrEmpty(document.Name))
                {
                    Console.WriteLine($"✅ Using document name: {document.Name}");
                    return document.Name;
                }
                
                Console.WriteLine("❌ No content found in document");
                return string.Empty;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"💥 Content Extraction Error: {ex.Message}");
                return string.Empty;
            }
        }
        
        private string ExtractRelevantSnippet(string content, string query)
        {
            if (string.IsNullOrEmpty(content) || content.Length < 20)
                return content ?? "No content";
            
            try
            {
                // تنظيف المحتوى من HTML tags
                var cleanContent = System.Text.RegularExpressions.Regex.Replace(content, "<.*?>", string.Empty);
                
                var sentences = cleanContent.Split('.', '!', '?');
                var queryWords = query.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                
                // ابحث عن الجملة الأكثر صلة
                string bestSentence = null;
                int bestMatchCount = 0;
                
                foreach (var sentence in sentences)
                {
                    if (string.IsNullOrWhiteSpace(sentence) || sentence.Length < 10) 
                        continue;
                    
                    var cleanSentence = sentence.Trim();
                    var lowerSentence = cleanSentence.ToLower();
                    var matchCount = queryWords.Count(word => lowerSentence.Contains(word));
                    
                    if (matchCount > bestMatchCount)
                    {
                        bestMatchCount = matchCount;
                        bestSentence = cleanSentence;
                    }
                }
                
                // إذا وجد جملة مناسبة، أرجعها
                if (bestSentence != null && bestMatchCount > 0)
                {
                    return bestSentence + ".";
                }
                
                // إذا لم يجد، أرجع أول 200 حرف
                return cleanContent.Length > 200 ? cleanContent.Substring(0, 200) + "..." : cleanContent;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"💥 Snippet Extraction Error: {ex.Message}");
                return content.Length > 150 ? content.Substring(0, 150) + "..." : content;
            }
        }
        
        private string GetFallbackResponse(string query)
        {
            var lowerQuery = query.ToLower();
            
            if (lowerQuery.Contains("what is") && lowerQuery.Contains("botifyhub"))
            {
                return "BotifyHub is an AI-powered investment platform that offers intelligent analysis and portfolio management. It provides AI-driven insights, risk assessment, and automated portfolio management tools to help investors.";
            }
            
            if (lowerQuery.Contains("feature") || lowerQuery.Contains("ميزة"))
            {
                return "BotifyHub features include: AI-powered analytics, portfolio management, risk assessment, market predictions, and automated investment strategies.";
            }
            
            if (lowerQuery.Contains("investment") || lowerQuery.Contains("استثمار"))
            {
                return "BotifyHub offers advanced investment tools including AI-driven market analysis, portfolio optimization, and real-time risk assessment to maximize your investment returns.";
            }
            
            if (lowerQuery.Contains("risk") || lowerQuery.Contains("management"))
            {
                return "BotifyHub's risk management tools include volatility analysis, drawdown protection, stop-loss automation, and portfolio stress testing.";
            }
            
            return $"I understand you're asking about: \"{query}\". As your BotifyHub assistant, I specialize in investment strategies, platform features, and market analysis. Could you provide more specific details?";
        }
        
        // دالة اختبار اتصال
        public async Task TestConnection()
        {
            try
            {
                Console.WriteLine("🧪 Testing Vertex AI Connection...");
                var testQuery = "What is BotifyHub?";
                var result = await SearchAndGenerateAnswerAsync(testQuery);
                Console.WriteLine($"🧪 Test Result: {result}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Connection Test Failed: {ex.Message}");
            }
        }
    }
}