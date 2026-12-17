# 產生 Simulant 繁中版的發布包。在這個資料夾開 PowerShell 執行：
#   powershell -ExecutionPolicy Bypass -File make-release.ps1
# 會先以 Release 組態編譯，再把 Simulant.dll、使用說明（目錄頁與「使用說明」資料夾）、入門指南 PDF、更新紀錄、授權檔與版本資訊打包成
#   release\Simulant-TC-<繁中版編號>.zip
# 這個檔案必須存成帶 BOM 的 UTF-8，否則 Windows PowerShell 會把中文讀成亂碼。
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_UI_LANGUAGE = 'en'
$env:VSLANG = '1033'
Set-Location -LiteralPath $PSScriptRoot
$utf8Bom = New-Object System.Text.UTF8Encoding($true)
try {
    # 繁中版編號：原版版本（csproj 的 Version）加上 TcBuild.Revision，規則與 TcBuild.Label 相同。
    $csproj = [System.IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Simulant\Simulant.csproj'))
    $versionMatch = [regex]::Match($csproj, '<Version>(\d+)\.(\d+)\.(\d+)\.(\d+)</Version>')
    if (-not $versionMatch.Success) { throw '在 Simulant.csproj 找不到四段式的 <Version>。' }
    $upstream = $versionMatch.Groups[1].Value + '.' + $versionMatch.Groups[2].Value + '.' + $versionMatch.Groups[3].Value + '.' + $versionMatch.Groups[4].Value
    $numbers = $versionMatch.Groups[1].Value + '.' + $versionMatch.Groups[2].Value + '.' + $versionMatch.Groups[3].Value
    if ([int]$versionMatch.Groups[4].Value -gt 0) { $numbers = $upstream }
    $tcSource = [System.IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Simulant\Core\TcBuild.cs'))
    $revisionMatch = [regex]::Match($tcSource, 'const\s+int\s+Revision\s*=\s*(\d+)\s*;')
    if (-not $revisionMatch.Success) { throw '在 TcBuild.cs 找不到 Revision。' }
    $label = $numbers + '-tc.' + $revisionMatch.Groups[1].Value
    Write-Output ('繁中版編號：' + $label + '（基於原版 ' + $upstream + '）')

    # 對應的提交。沒有安裝 git 或不在 git 資料夾時標為未知。
    $commit = '未知'
    $dirty = ''
    try {
        $head = (& git rev-parse HEAD 2>$null)
        if ($LASTEXITCODE -eq 0 -and $head) {
            $commit = ($head | Select-Object -First 1).Trim()
            $changes = (& git status --porcelain --untracked-files=no 2>$null)
            if ($changes) { $dirty = '（注意：建置時有尚未提交的修改）' }
        }
    } catch { }
    Write-Output ('對應提交：' + $commit + $dirty)

    Write-Output '開始編譯（Release）…'
    # 外部程式寫到錯誤輸出時，Stop 會讓整個指令碼中止；編譯期間暫時改回 Continue，改用結束碼判斷成敗。
    $ErrorActionPreference = 'Continue'
    $buildLog = & dotnet build 'Simulant\Simulant.csproj' -c Release -nologo -consoleLoggerParameters:NoSummary 2>&1 | Out-String
    $buildExit = $LASTEXITCODE
    $ErrorActionPreference = 'Stop'
    if ($buildExit -ne 0) {
        Write-Output $buildLog
        throw ('編譯失敗，結束碼 ' + $buildExit + '。ACT 如果正在使用 Simulant.dll，請先關閉 ACT 或移除外掛。')
    }

    $dll = Join-Path $PSScriptRoot 'Simulant\bin\Release\Simulant.dll'
    # 使用說明是目錄頁（使用說明.md）加上各頁（使用說明\*.md），頁面之間用相對連結，所以兩者要放在同一層。
    $required = @($dll, (Join-Path $PSScriptRoot 'docs\使用說明.md'), (Join-Path $PSScriptRoot 'docs\使用說明'), (Join-Path $PSScriptRoot 'docs\更新紀錄.md'), (Join-Path $PSScriptRoot 'LICENSE'), (Join-Path $PSScriptRoot 'COPYING.md'))
    foreach ($file in $required) {
        if (-not (Test-Path -LiteralPath $file)) { throw ('找不到要打包的檔案：' + (Split-Path -Leaf $file)) }
    }

    $releaseRoot = Join-Path $PSScriptRoot 'release'
    $name = 'Simulant-TC-' + $label
    $stage = Join-Path $releaseRoot $name
    $zip = Join-Path $releaseRoot ($name + '.zip')
    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
    if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
    New-Item -ItemType Directory -Path $stage -Force | Out-Null
    foreach ($file in $required) { Copy-Item -LiteralPath $file -Destination $stage -Recurse }

    # 給玩家的入門指南 PDF（tools\guide-pdf，從使用說明產生）。需要 Python 3.9 以上與 Microsoft Edge。
    # 相依套件裝在 release\pyenv 這個獨立環境，不動到本機的 Python。
    $python = Get-Command python -ErrorAction SilentlyContinue
    if (-not $python) { throw '找不到 Python（產生入門指南 PDF 需要 Python 3.9 以上）。' }
    $pyenv = Join-Path $releaseRoot 'pyenv'
    $pyexe = Join-Path $pyenv 'Scripts\python.exe'
    $guidePdf = Join-Path $stage '仿生石入門指南.pdf'
    Write-Output '產生入門指南 PDF…'
    # pip 的警告寫在錯誤輸出，Stop 會讓整個指令碼中止；這段暫時改回 Continue，改用結束碼判斷成敗。
    $ErrorActionPreference = 'Continue'
    $consoleEncoding = $null
    try { $consoleEncoding = [Console]::OutputEncoding; [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false) } catch { }
    $guideLog = ''
    $guideExit = 0
    if (-not (Test-Path -LiteralPath $pyexe)) {
        $guideLog += (& $python.Source -m venv $pyenv 2>&1 | Out-String)
        $guideExit = $LASTEXITCODE
    }
    if ($guideExit -eq 0) {
        $guideLog += (& $pyexe -m pip install -q --disable-pip-version-check -r (Join-Path $PSScriptRoot 'tools\guide-pdf\requirements.txt') 2>&1 | Out-String)
        $guideExit = $LASTEXITCODE
    }
    if ($guideExit -eq 0) {
        $guideLog += (& $pyexe (Join-Path $PSScriptRoot 'tools\guide-pdf\build_guide.py') --version $label --output $guidePdf 2>&1 | Out-String)
        $guideExit = $LASTEXITCODE
    }
    if ($consoleEncoding) { try { [Console]::OutputEncoding = $consoleEncoding } catch { } }
    $ErrorActionPreference = 'Stop'
    if ($guideLog.Trim()) { Write-Output $guideLog.Trim() }
    if ($guideExit -ne 0 -or -not (Test-Path -LiteralPath $guidePdf)) { throw ('產生入門指南 PDF 失敗，結束碼 ' + $guideExit + '（原因見上方輸出）。') }

    $hash = (Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash
    $info = @(
        ('仿生石（Simulant）繁中版 ' + $label),
        ('基於原版：' + $upstream),
        ('對應提交：' + $commit + $dirty),
        ('建置時間：' + (Get-Date -Format 'yyyy-MM-dd HH:mm:ss zzz')),
        ('Simulant.dll SHA-256：' + $hash),
        '',
        '原始碼（GPLv3）：https://github.com/lancepokaiwang/Simulant',
        '原版：https://github.com/MnFeN/Simulant',
        '',
        '第一次使用請看「仿生石入門指南.pdf」（給玩家的入門指南，可以印出來看）。完整的使用說明見「使用說明.md」（目錄頁，各頁在「使用說明」資料夾），這一版新增或修改的功能見「更新紀錄.md」。授權條款見 LICENSE，第三方內容說明見 COPYING.md。'
    )
    [System.IO.File]::WriteAllLines((Join-Path $stage '版本資訊.txt'), $info, $utf8Bom)

    Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -Force
    $size = [math]::Round((Get-Item -LiteralPath $zip).Length / 1MB, 2)
    Write-Output ('發布包：release\' + $name + '.zip（' + $size + ' MB）')
    Write-Output ('RELEASE-OK ' + $name + '.zip')
    Write-Output ('內容：' + ((Get-ChildItem -LiteralPath $stage | ForEach-Object { $_.Name }) -join '、'))
    exit 0
} catch {
    Write-Output 'RELEASE-FAILED'
    Write-Output ('發布包製作失敗：' + $_.Exception.Message)
    exit 1
}
