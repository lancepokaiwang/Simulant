# Simulant 自動編譯監看。在這個資料夾開 PowerShell 執行：
#   powershell -ExecutionPolicy Bypass -File build-watch.ps1
# 只要 build-request.txt 的內容改變，就執行一次 dotnet build，並把結果寫到 build-output.txt。
# 按 Ctrl+C 結束。
$ErrorActionPreference = 'Continue'
Set-Location -LiteralPath $PSScriptRoot
$request = Join-Path $PSScriptRoot 'build-request.txt'
$output = Join-Path $PSScriptRoot 'build-output.txt'
$last = ''
Write-Host '監看中：等待 build-request.txt 變更（Ctrl+C 結束）'
while ($true) {
    if (Test-Path -LiteralPath $request) {
        $id = (Get-Content -LiteralPath $request -Raw -ErrorAction SilentlyContinue)
        if ($id -and $id.Trim() -ne $last) {
            $last = $id.Trim()
            Write-Host ("[{0}] 開始編譯，請求 {1}" -f (Get-Date -Format 'HH:mm:ss'), $last)
            $log = & dotnet build 'Simulant\Simulant.csproj' -c Release -nologo -consoleLoggerParameters:NoSummary 2>&1 | Out-String
            $code = $LASTEXITCODE
            $text = "request=$last`r`nexit=$code`r`nfinished=$(Get-Date -Format o)`r`n----`r`n$log"
            [System.IO.File]::WriteAllText($output, $text, (New-Object System.Text.UTF8Encoding($false)))
            Write-Host ("[{0}] 編譯結束，結束碼 {1}" -f (Get-Date -Format 'HH:mm:ss'), $code)
        }
    }
    Start-Sleep -Milliseconds 800
}
