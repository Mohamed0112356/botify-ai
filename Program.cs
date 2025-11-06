using BotifyHub.Services;

var builder = WebApplication.CreateBuilder(args);

// ✅ 1. إعداد الخدمات الأساسية
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();

// ✅ 2. تهيئة إعدادات Google Cloud
builder.Services.AddSingleton(provider =>
{
    var config = provider.GetRequiredService<IConfiguration>();
    return new GoogleCloudConfig
    {
        ProjectId = config["GoogleCloud:ProjectId"] ?? "",
        VertexAIDataStoreId = config["GoogleCloud:VertexAI:DataStoreId"] ?? "",
        VertexAILocation = config["GoogleCloud:VertexAI:Location"] ?? "global"
    };
});

// ✅ 3. تسجيل الخدمات المطلوبة بالتسلسل الصحيح
builder.Services.AddSingleton<KnowledgeService>();
builder.Services.AddScoped<CloudStorageService>();
builder.Services.AddScoped<VertexAISearchService>();

builder.Services.AddScoped<IChatService>(provider =>
{
    var config = provider.GetRequiredService<IConfiguration>();
    var searchService = provider.GetRequiredService<VertexAISearchService>();
    var knowledgeService = provider.GetRequiredService<KnowledgeService>();
    var geminiApiKey = config["GoogleCloud:GeminiApiKey"];

    return new SmartAIService(searchService, knowledgeService, geminiApiKey);
});

builder.Services.AddScoped<ChatService>(); // خدمة داخلية
builder.Services.AddHostedService<DataSyncService>(); // مزامنة البيانات

var app = builder.Build();

// ✅ 4. إعداد الـ Middleware
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

// ✅ 5. Endpoint لاختبار Google Cloud Storage
app.MapGet("/test-storage", async (CloudStorageService storageService) =>
{
    try
    {
        var dataPath = "Data/";
        await storageService.SyncDataFolderAsync(dataPath);

        return Results.Json(new
        {
            success = true,
            message = "✅ Cloud Storage test completed successfully",
            action = "Files synchronized with Google Cloud Storage"
        });
    }
catch (Exception ex)
{
    string credsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Keys", "google-credentials.json");

    return Results.Json(new
    {
        success = false,
        error = ex.Message,
        details = "Make sure the Google credentials file exists and is accessible.",
        help = $"Set environment variable manually if needed:\n$env:GOOGLE_APPLICATION_CREDENTIALS='{credsPath}'"
    });
}
});

// ✅ 6. Endpoint لتحميل ملفات محددة
app.MapGet("/upload-file", async (CloudStorageService storageService) =>
{
    try
    {
        var filesToUpload = new[]
        {
            "Data/BotifyHub_Platform_Info.txt",
            "Data/FAQ_BotifyHub.txt",
            "Data/Investment_Features.txt"
        };

        var results = new List<object>();

        foreach (var filePath in filesToUpload)
        {
            if (File.Exists(filePath))
            {
                var fileName = Path.GetFileName(filePath);
                await storageService.UploadKnowledgeFileAsync(filePath, $"knowledge/{fileName}");
                results.Add(new { file = fileName, status = "uploaded" });
            }
            else
            {
                results.Add(new { file = filePath, status = "not_found" });
            }
        }

        return Results.Json(new { success = true, uploads = results });
    }
    catch (Exception ex)
    {
        return Results.Json(new { success = false, error = ex.Message });
    }
});

// ✅ 7. اختبار الذكاء الاصطناعي (Gemini + Vertex)
app.MapGet("/test-ai", async (IChatService chatService) =>
{
    try
    {
        var testQuestions = new[]
        {
            "What is BotifyHub?",
            "Why should I choose BotifyHub?",
            "What is your business model?",
            "How does the update system work?",
            "What are your competitive advantages?",
            "Tell me about your funding strategy",
            "Hello!",
            "Who are you?"
        };

        var results = new List<object>();

        foreach (var question in testQuestions)
        {
            var response = await chatService.ProcessMessageAsync(question);
            results.Add(new
            {
                question,
                answer = response.ResponseText,
                confidence = response.Confidence,
                usesVertexAI = response.ResponseText?.Contains("Based on BotifyHub Knowledge Base") ?? false,
                usesGeminiAI = response.Sources?.Contains("Gemini AI") ?? false,
                isSuccessful = response.IsSuccessful,
                sources = response.Sources
            });
        }

        return Results.Json(new { success = true, tests = results });
    }
    catch (Exception ex)
    {
        return Results.Json(new { success = false, error = ex.Message });
    }
});

// ✅ 8. اختبار Vertex AI فقط
app.MapGet("/test-vertex", async (VertexAISearchService vertexService) =>
{
    try
    {
        var result = await vertexService.SearchAndGenerateAnswerAsync("What is BotifyHub's vision?");
        return Results.Json(new
        {
            success = true,
            result,
            usesVertexAI = result?.Contains("Based on BotifyHub Knowledge Base") ?? false,
            length = result?.Length ?? 0
        });
    }
    catch (Exception ex)
    {
        return Results.Json(new
        {
            success = false,
            error = ex.Message,
            stackTrace = ex.StackTrace
        });
    }
});

// ✅ 9. اختبار Gemini AI فقط
app.MapGet("/test-gemini", async (IChatService chatService) =>
{
    try
    {
        var response = await chatService.ProcessMessageAsync("Hello! Tell me about BotifyHub's investment potential.");
        return Results.Json(new
        {
            success = true,
            result = response.ResponseText,
            usesGeminiAI = response.Sources?.Contains("Gemini AI") ?? false,
            confidence = response.Confidence,
            sources = response.Sources
        });
    }
    catch (Exception ex)
    {
        return Results.Json(new { success = false, error = ex.Message });
    }
});

// ✅ 10. اختبار قاعدة المعرفة (Knowledge Base)
app.MapGet("/test-knowledge", async (KnowledgeService knowledgeService) =>
{
    try
    {
        var knowledge = await knowledgeService.GetBotifyHubKnowledge();
        return Results.Json(new
        {
            success = true,
            knowledgeLength = knowledge.Length,
            knowledgePreview = knowledge.Substring(0, Math.Min(500, knowledge.Length)) + "...",
            filesLoaded = knowledge.Contains("BotifyHub_Platform_Info.txt") &&
                          knowledge.Contains("FAQ_BotifyHub.txt") &&
                          knowledge.Contains("Investment_Features.txt")
        });
    }
    catch (Exception ex)
    {
        return Results.Json(new { success = false, error = ex.Message });
    }
});

// ✅ 11. Endpoint لفحص حالة النظام العامة
app.MapGet("/health", () =>
{
    return Results.Json(new
    {
        status = "healthy",
        service = "BotifyHub AI Assistant",
        timestamp = DateTime.UtcNow,
        features = new[]
        {
            "Gemini AI Integration",
            "Vertex AI Search",
            "Google Cloud Storage",
            "Real-time Data Sync",
            "BotifyHub Knowledge Base",
            "Blazor Web Interface"
        }
    });
});

app.Run();

// ✅ 12. كلاس الإعدادات
public class GoogleCloudConfig
{
    public string ProjectId { get; set; } = string.Empty;
    public string VertexAIDataStoreId { get; set; } = string.Empty;
    public string VertexAILocation { get; set; } = string.Empty;
}
