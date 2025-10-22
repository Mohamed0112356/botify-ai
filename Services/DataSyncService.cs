using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace BotifyHub.Services
{
    public class DataSyncService : IHostedService
    {
        private readonly CloudStorageService _storageService;
        private readonly VertexAISearchService _searchService;
        private readonly IConfiguration _configuration;
        private readonly string? _dataPath;
        private FileSystemWatcher? _watcher;

        public DataSyncService(CloudStorageService storageService, 
                             VertexAISearchService searchService,
                             IConfiguration configuration)
        {
            _storageService = storageService;
            _searchService = searchService;
            _configuration = configuration;
            _dataPath = _configuration["BotifyHub:KnowledgeBasePath"];
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(_dataPath))
            {
                Console.WriteLine("? Data path not configured");
                return;
            }

            // ?????? ???????? ??? ??? ???????
            await SyncAllDataAsync();
            
            // ?????? ????????? ?? ???????
            StartFileWatcher();
        }

        private async Task SyncAllDataAsync()
        {
            try
            {
                Console.WriteLine("?? Starting data synchronization...");
                
                // ??? ??????? ??? Cloud Storage
                await _storageService.SyncDataFolderAsync(_dataPath!);
                
                // TODO: ????? Vertex AI Search ????? ???? ??????
                Console.WriteLine("? Data sync completed (Cloud Storage ready for implementation)");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"? Data sync failed: {ex.Message}");
            }
        }

        private void StartFileWatcher()
        {
            if (string.IsNullOrEmpty(_dataPath)) return;

            _watcher = new FileSystemWatcher(_dataPath, "*.txt")
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName,
                EnableRaisingEvents = true
            };

            _watcher.Changed += async (sender, e) => await OnFileChangedAsync(e);
            _watcher.Created += async (sender, e) => await OnFileChangedAsync(e);
            
            Console.WriteLine($"?? Watching for changes in: {_dataPath}");
        }

        private async Task OnFileChangedAsync(FileSystemEventArgs e)
        {
            Console.WriteLine($"?? File changed: {e.Name}");
            await Task.Delay(1000); // ????? ??? ????? ???????
            await SyncAllDataAsync();
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            _watcher?.Dispose();
            return Task.CompletedTask;
        }
    }
}
