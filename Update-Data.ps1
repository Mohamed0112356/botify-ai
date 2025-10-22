function Update-BotifyHubData {
    $bucket = "gs://botifyhub-documents-2025"
    $dataPath = "D:\botifyhub-qa\Data"
    
    Write-Host " تحديث ملفات BotifyHub..." -ForegroundColor Yellow
    try { gsutil rm "$bucket/*.txt" } catch { }
    
    Get-ChildItem -Path $dataPath -Filter "*.txt" | ForEach-Object {
        gsutil cp "$($_.FullName)" "$bucket/"
        Write-Host "✅ $($_.Name)" -ForegroundColor Green
    }
    
    Write-Host "🎉 تم التحديث!" -ForegroundColor Cyan
}
