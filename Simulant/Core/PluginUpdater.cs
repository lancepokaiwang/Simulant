using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Simulant.Core
{
    /// <summary>
    /// 啟動檢查和選單共用的更新入口。
    /// 繁中服分支：改寫原版的更新功能。原版會從原作者的發布頁與網盤下載，裝上後繁中版會變成不支援繁中服的原版，
    /// 所以這裡只認繁中版的 GitHub 發布（<see cref="TcRelease"/>）。發現新版只通知，使用者按了才下載安裝。
    /// </summary>
    internal sealed class PluginUpdater : IDisposable
    {
        private readonly PluginHost _host;
        private readonly Version _currentVersion;
        private readonly HttpClient _http;
        private readonly CancellationTokenSource _stop = new CancellationTokenSource();
        private readonly object _gate = new object();
        private bool _running;
        private bool _disposed;
        private volatile TcRelease _installedRelease;

        internal PluginUpdater(PluginHost host, Version currentVersion, HttpMessageHandler handler = null)
        {
            _host = host;
            _currentVersion = currentVersion;
            _http = new HttpClient(handler ?? new HttpClientHandler
            {
                SslProtocols = System.Security.Authentication.SslProtocols.Tls12
            });
            _http.Timeout = Timeout.InfiniteTimeSpan;
            _http.MaxResponseContentBufferSize = TcRelease.MaxPackageBytes;
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("Simulant/" + currentVersion);
            _http.DefaultRequestHeaders.CacheControl = new System.Net.Http.Headers.CacheControlHeaderValue
            {
                NoCache = true
            };
        }

        /// <summary>已經換好新的 DLL，等重新載入後生效。</summary>
        internal bool ReloadPending => _installedRelease != null;

        internal Task CheckAsync() => RunAsync(false);
        internal Task InstallAsync() => RunAsync(true);

        private async Task RunAsync(bool install)
        {
            lock (_gate)
            {
                if (_disposed)
                    return;

                if (_running)
                {
                    _host.LogRuntime("正在檢查或安裝更新，請稍候。");
                    return;
                }

                _running = true;
            }

            TcRelease release = null;

            try
            {
                // 在呼叫的執行緒取得 ACT 登記的原始路徑；從位元組載入的組件沒有 Location。
                var path = _host.PluginFilePath;
                release = TcRelease.Parse(System.Text.Encoding.UTF8.GetString(
                    await GetBytesAsync(TcRelease.LatestUrl, TimeSpan.FromSeconds(15)).ConfigureAwait(false)));
                _stop.Token.ThrowIfCancellationRequested();

                if (_installedRelease != null && !release.IsNewerThan(_installedRelease.Revision, _installedRelease.Patch))
                {
                    ReportInstalled(_installedRelease);
                    return;
                }

                if (!release.IsNewerThan(TcBuild.Revision, TcBuild.Patch))
                {
                    _host.LogRuntime($"{TcBuild.Describe(_currentVersion)}。已經是最新版（GitHub 最新發布：{release.Label}）。");
                    return;
                }

                if (!install)
                {
                    var found = $"有新版 {release.Label}，目前是 {TcBuild.Label(_currentVersion)}。";
                    _host.LogRuntime(found + "要更新請到「選單 → 更新 → 安裝更新」。");
                    _host.ShowUpdateNotification(found + "\n要下載並安裝嗎？", "下載並安裝", () => _ = InstallAsync());
                    return;
                }

                _host.LogRuntime($"正在從 GitHub 下載 {release.Label}…");
                await DownloadAndReplaceAsync(release, path).ConfigureAwait(false);
                ReportInstalled(release);
            }
            catch (OperationCanceledException) when (_stop.IsCancellationRequested)
            {
            }
            catch (Exception error)
            {
                if (_stop.IsCancellationRequested)
                    return;

                var reason = error is OperationCanceledException ? "連線逾時。" : error.GetBaseException().Message;
                if (!install)
                {
                    _host.LogRuntime($"{TcBuild.Describe(_currentVersion)}。檢查更新失敗：{reason}");
                    return;
                }

                var failed = "安裝更新失敗，外掛維持原本的版本。原因：" + reason;
                _host.LogWarning(failed + "也可以到「選單 → 更新 → 開啟發布頁面」手動下載。");
                _host.ShowUpdateNotification(failed, "開啟發布頁面", _host.OpenReleasePage);
            }
            finally
            {
                lock (_gate)
                {
                    _running = false;

                    if (_disposed)
                        ReleaseResources();
                }
            }
        }

        private void ReportInstalled(TcRelease release)
        {
            var installed = $"已下載並安裝 {release.Label}。";
            _host.LogRuntime(installed + "請到「選單 → 更新 → 重新載入以完成更新」；沒有重新載入的話，下次啟動 ACT 時生效。");
            _host.ShowUpdateNotification(installed + "\n要現在重新載入外掛嗎？不重新載入的話，下次啟動 ACT 時生效。",
                "立即重新載入", _host.ReloadAfterUpdate);
        }

        private async Task<byte[]> GetBytesAsync(string url, TimeSpan limit)
        {
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token))
            {
                timeout.CancelAfter(limit);

                // 預設會讀完整個內容才回來，所以時限包含下載。
                using (var response = await _http.GetAsync(url, timeout.Token).ConfigureAwait(false))
                {
                    response.EnsureSuccessStatusCode();
                    return await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                }
            }
        }

        private async Task DownloadAndReplaceAsync(TcRelease release, string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                throw new IOException("找不到 ACT 登記的外掛檔案，無法確定更新位置。");

            var package = await GetBytesAsync(release.DownloadUrl, TimeSpan.FromMinutes(3)).ConfigureAwait(false);
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";

            try
            {
                release.ExtractDll(package, temporary);

                lock (_gate)
                {
                    _stop.Token.ThrowIfCancellationRequested();
                    // 在同一個資料夾整個替換，舊檔留成 .bak；失敗時原檔仍可使用。
                    File.Replace(temporary, path, path + ".bak");
                    _installedRelease = release;
                }
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
        }

        public void Dispose()
        {
            lock (_gate)
            {
                if (_disposed)
                    return;

                _stop.Cancel();
                _disposed = true;

                if (!_running)
                    ReleaseResources();
            }
        }

        private void ReleaseResources()
        {
            _http.Dispose();
            _stop.Dispose();
        }
    }
}
