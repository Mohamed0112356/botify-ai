using System;
using System.IO;
using System.Threading.Tasks;
using System.Linq;

namespace BotifyHub.Services
{
    public class KnowledgeService
    {
        private readonly string _dataPath;

        public KnowledgeService()
        {
            _dataPath = Path.Combine(Directory.GetCurrentDirectory(), "Data");
            Console.WriteLine($"📚 KnowledgeService Initialized - Data Path: {_dataPath}");
        }

        public async Task<string> GetBotifyHubKnowledge()
        {
            try
            {
                var knowledge = new System.Text.StringBuilder();
                knowledge.AppendLine("=== BOTIFYHUB COMPREHENSIVE KNOWLEDGE BASE ===");

                // ✅ الملفات الأساسية (الكود الأصلي)
                var coreFiles = new[]
                {
                    "BotifyHub_Platform_Info.txt",
                    "FAQ_BotifyHub.txt", 
                    "Investment_Features.txt"
                };

                // ✅ الملفات التفصيلية الجديدة (تمت إضافتها)
                var detailedFiles = new[]
                {
                    "Detailed/Business_Model_Details.txt",
                    "Detailed/Technical_Specs.txt", 
                    "Detailed/Investment_Deck.txt"
                };

                // ✅ تحميل جميع الملفات (الأساسية + الجديدة)
                foreach (var file in coreFiles.Concat(detailedFiles))
                {
                    var filePath = Path.Combine(_dataPath, file);
                    if (File.Exists(filePath))
                    {
                        var content = await File.ReadAllTextAsync(filePath);
                        knowledge.AppendLine($"--- {file} ---");
                        knowledge.AppendLine(content);
                        knowledge.AppendLine();
                        Console.WriteLine($"✅ Loaded: {file} - {content.Length} chars");
                    }
                    else
                    {
                        Console.WriteLine($"❌ File not found: {file}");
                        knowledge.AppendLine($"--- {file} --- [FILE NOT FOUND]");
                    }
                }

                return knowledge.ToString();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"💥 KnowledgeService Error: {ex.Message}");
                return "BotifyHub is an AI bot marketplace platform connecting creators with users.";
            }
        }

        public async Task<string> GetRelevantKnowledge(string question)
        {
            var fullKnowledge = await GetBotifyHubKnowledge();
            return fullKnowledge;
        }
    }
}