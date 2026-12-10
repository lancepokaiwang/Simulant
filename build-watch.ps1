# Simulant 自動編譯監看。在這個資料夾開 PowerShell 執行：
#   powershell -ExecutionPolicy Bypass -File build-watch.ps1
# 只要 build-request.txt 的內容改變，就執行一次 dotnet build，並把結果寫到 build-output.txt。
# 請求內容以 test- 開頭時改為執行單元測試（dotnet test Simulant.Tests），不編譯外掛本體。
# 請求內容以 release- 開頭時改為產生發布包（make-release.ps1，會先編譯）。
# 按 Ctrl+C 結束。
$ErrorActionPreference = 'Continue'
# 讓 dotnet 的訊息固定輸出英文；中文訊息經過主控台轉碼後寫進檔案會變成亂碼。
$env:DOTNET_CLI_UI_LANGUAGE = 'en'
$env:VSLANG = '1033'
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
            if ($last -like 'test-*') {
                Write-Host ("[{0}] 開始單元測試，請求 {1}" -f (Get-Date -Format 'HH:mm:ss'), $last)
                $log = & dotnet test 'Simulant.Tests\Simulant.Tests.csproj' -c Release --nologo 2>&1 | Out-String
            } elseif ($last -like 'release-*') {
                Write-Host ("[{0}] 開始製作發布包，請求 {1}" -f (Get-Date -Format 'HH:mm:ss'), $last)
                $log = & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'make-release.ps1') 2>&1 | Out-String
            } else {
                Write-Host ("[{0}] 開始編譯，請求 {1}" -f (Get-Date -Format 'HH:mm:ss'), $last)
                $log = & dotnet build 'Simulant\Simulant.csproj' -c Release -nologo -consoleLoggerParameters:NoSummary 2>&1 | Out-String
            }
            $code = $LASTEXITCODE
            $text = "request=$last`r`nexit=$code`r`nfinished=$(Get-Date -Format o)`r`n----`r`n$log"
            [System.IO.File]::WriteAllText($output, $text, (New-Object System.Text.UTF8Encoding($false)))
            Write-Host ("[{0}] 結束，結束碼 {1}" -f (Get-Date -Format 'HH:mm:ss'), $code)
        }
    }
    Start-Sleep -Milliseconds 800
}
