# 從 FF Logs 的公開戰報抓「敵方」的事件（讀條、技能、可否選中、位置），存成 JSON 供校正時間軸用。
# 只抓首領與場上物件的資料：不要求玩家名單，輸出裡的玩家只有戰報內的編號。
#
# 用法（在版本庫根目錄，用 PowerShell 執行）：
#   列出戰報裡的每一場：  .\tools\fflogs\fetch.ps1 -Report 戰報代碼
#   抓其中一場：          .\tools\fflogs\fetch.ps1 -Report 戰報代碼 -Fight 場次編號
#
# 戰報代碼是戰報網址 /reports/ 後面那一段。憑證讀自 fflogs_api\key.yml（CLIENT_ID 與 CLIENT_SECRET 兩行），
# 輸出寫到 fflogs_data\；這兩個資料夾都列在 .gitignore，不會進版本庫。
# 網址依 FF Logs 的 API 文件：https://www.fflogs.com/api/docs
param(
    [Parameter(Mandatory = $true)][string]$Report,
    [int]$Fight = 0
)
$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)

$key = @{}
foreach ($line in Get-Content (Join-Path $root 'fflogs_api\key.yml')) {
    if ($line -match '^\s*([A-Za-z_]+)\s*:\s*"?([^"#]+?)"?\s*$') { $key[$Matches[1]] = $Matches[2].Trim().Trim("'") }
}
if (-not $key['CLIENT_ID'] -or -not $key['CLIENT_SECRET']) { throw 'fflogs_api\key.yml 裡找不到 CLIENT_ID 或 CLIENT_SECRET。' }

$basic = [Convert]::ToBase64String([Text.Encoding]::ASCII.GetBytes($key['CLIENT_ID'] + ':' + $key['CLIENT_SECRET']))
$token = (Invoke-RestMethod -Method Post -Uri 'https://www.fflogs.com/oauth/token' `
        -Headers @{ Authorization = "Basic $basic" } -Body @{ grant_type = 'client_credentials' }).access_token
$headers = @{ Authorization = "Bearer $token" }

function Invoke-Query([string]$query, $variables) {
    $body = @{ query = $query; variables = $variables } | ConvertTo-Json -Depth 10
    $result = Invoke-RestMethod -Method Post -Uri 'https://www.fflogs.com/api/v2/client' -Headers $headers `
        -ContentType 'application/json; charset=utf-8' -Body ([Text.Encoding]::UTF8.GetBytes($body))
    if ($result.errors) { throw ($result.errors | ConvertTo-Json -Depth 10) }
    return $result.data
}

$fights = (Invoke-Query 'query($code:String!){reportData{report(code:$code){fights{id name encounterID startTime endTime kill lastPhase fightPercentage}}}}' @{ code = $Report }).reportData.report.fights
if ($Fight -eq 0) {
    $fights | Format-Table id, name, kill, lastPhase, fightPercentage, @{ n = '秒數'; e = { [int](($_.endTime - $_.startTime) / 1000) } }
    Write-Host '再執行一次並加上 -Fight 場次編號（挑打得最遠的那一場）。'
    return
}
$target = $fights | Where-Object { $_.id -eq $Fight }
if (-not $target) { throw "戰報裡沒有第 $Fight 場。" }

$out = Join-Path $root 'fflogs_data'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$prefix = Join-Path $out ("{0}_{1}" -f $Report, $Fight)

# 技能名稱與敵方角色（不含玩家）。
$master = Invoke-Query 'query($code:String!){reportData{report(code:$code){masterData{abilities{gameID name} actors(type:"NPC"){id gameID name subType}}}}}' @{ code = $Report }
@{ fight = $target; masterData = $master.reportData.report.masterData } | ConvertTo-Json -Depth 20 -Compress |
    Set-Content -Encoding UTF8 "$prefix`_info.json"

$eventsQuery = 'query($code:String!,$fight:[Int]!,$start:Float!,$end:Float!){reportData{report(code:$code){events(fightIDs:$fight,startTime:$start,endTime:$end,hostilityType:Enemies,dataType:All,includeResources:true,limit:10000){data nextPageTimestamp}}}}'
$all = New-Object System.Collections.ArrayList
$start = [double]$target.startTime
while ($true) {
    $page = (Invoke-Query $eventsQuery @{ code = $Report; fight = @($Fight); start = $start; end = [double]$target.endTime }).reportData.report.events
    foreach ($event in $page.data) { [void]$all.Add($event) }
    Write-Host ("已取得 {0} 筆" -f $all.Count)
    if (-not $page.nextPageTimestamp) { break }
    $start = [double]$page.nextPageTimestamp
}
$all | ConvertTo-Json -Depth 20 -Compress | Set-Content -Encoding UTF8 "$prefix`_events.json"
Write-Host "完成：$prefix`_info.json、$prefix`_events.json"
