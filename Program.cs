using BotifyHub.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();

// Configure Google Cloud Services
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

// ✅ التسجيل بالترتيب الصحيح مع جميع الخدمات
builder.Services.AddSingleton<KnowledgeService>(); // أضف هذا السطر
builder.Services.AddScoped<CloudStorageService>();
builder.Services.AddScoped<VertexAISearchService>();
builder.Services.AddScoped<IChatService>(provider =>
{
    var config = provider.GetRequiredService<IConfiguration>();
    var searchService = provider.GetRequiredService<VertexAISearchService>();
    var knowledgeService = provider.GetRequiredService<KnowledgeService>(); // أضف هذا
    var geminiApiKey = config["GoogleCloud:GeminiApiKey"];

    // استخدام SmartAIService الجديد مع Gemini AI + Knowledge Base
    return new SmartAIService(searchService, knowledgeService, geminiApiKey);
});

// الاحتفاظ بالخدمة الأساسية للاستخدام الداخلي
builder.Services.AddScoped<ChatService>();

// ✅ تسجيل DataSyncService كخدمة مستضافة
builder.Services.AddHostedService<DataSyncService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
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

// ✅ إضافة endpoint لاختبار Cloud Storage
app.MapGet("/test-storage", async (CloudStorageService storageService) =>
{
    try
    {
        await storageService.ListBucketFilesAsync();
        var dataPath = "Data/";
        await storageService.SyncDataFolderAsync(dataPath);
        
        return Results.Json(new { 
            success = true, 
            message = "Cloud Storage test completed successfully",
            action = "Files synchronized with Google Cloud Storage"
        });
    }
    catch (Exception ex)
    {
        return Results.Json(new { 
            success = false, 
            error = ex.Message,
            details = "Make sure GOOGLE_APPLICATION_CREDENTIALS is set correctly and the bucket exists",
            help = "Set environment variable: $env:GOOGLE_APPLICATION_CREDENTIALS='D:\\botifyhub-qa\\Keys\\google-credentials.json'"
        });
    }
});

// ✅ إضافة endpoint لتحميل ملف محدد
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

// إضافة endpoint لاختبار الذكاء الاصطناعي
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

// إضافة endpoint لاختبار Vertex AI مباشرة
app.MapGet("/test-vertex", async (VertexAISearchService vertexService) =>
{
    try
    {
        var result = await vertexService.SearchAndGenerateAnswerAsync("What is BotifyHub's vision?");
        return Results.Json(new { 
            success = true, 
            result = result,
            usesVertexAI = result?.Contains("Based on BotifyHub Knowledge Base") ?? false,
            length = result?.Length ?? 0
        });
    }
    catch (Exception ex)
    {
        return Results.Json(new { 
            success = false, 
            error = ex.Message,
            stackTrace = ex.StackTrace
        });
    }
});

// إضافة endpoint لاختبار Gemini AI مباشرة
app.MapGet("/test-gemini", async (IChatService chatService) =>
{
    try
    {
        var response = await chatService.ProcessMessageAsync("Hello! Tell me about BotifyHub's investment potential.");
        return Results.Json(new { 
            success = true, 
            result = response.ResponseText,
            usesGeminiAI = response.Sources?.Contains("Gemini AI") ?? false,
            confidence = response.Confidence,
            sources = response.Sources
        });
    }
    catch (Exception ex)
    {
        return Results.Json(new { 
            success = false, 
            error = ex.Message
        });
    }
});

// ✅ إضافة endpoint جديد لاختبار Knowledge Base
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
        return Results.Json(new { 
            success = false, 
            error = ex.Message
        });
    }
});

// ✅ إضافة endpoint للصحة العامة للنظام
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

public class GoogleCloudConfig
{
    public string ProjectId { get; set; } = string.Empty;
    public string VertexAIDataStoreId { get; set; } = string.Empty;
    public string VertexAILocation { get; set; } = string.Empty;
}