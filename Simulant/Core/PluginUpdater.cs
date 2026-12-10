using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Simulant.Core
{
    /// <summary>启动检查和菜单共用的更新入口，安装使用查到该版本的渠道。</summary>
    internal sealed class PluginUpdater : IDisposable
    {
        internal const string ReleasesUrl = "https://github.com/MnFeN/Simulant/releases";
        internal const string FallbackVersionUrl = "https://1824544011.cdn.123clouddisk.com/1824544011/Simulant/version.txt";
        internal const string FallbackDownloadUrl = "https://1824544011.cdn.123clouddisk.com/1824544011/Simulant/Simulant.dll";
        /// <summary>
        /// 繁中服分支：停用更新檢查與自動安裝。更新來源是原作者的發布頁與網盤，
        /// 安裝後會把繁中版的 DLL 換成原版（原版不支援繁中服客戶端）。
        /// </summary>
        internal static readonly bool Enabled = false;
        private readonly PluginHost _host;
        private readonly Version _currentVersion;
        private readonly HttpClient _http;
        private readonly CancellationTokenSource _stop = new CancellationTokenSource();
        private readonly object _gate = new object();
        private bool _running;
        private bool _disposed;
        private Release _pendingRelease;
        private Release _installedRelease;

        private sealed class Release
        {
            internal Release(Version version, string source, string downloadUrl)
            {
                Version = version;
                Source = source;
                DownloadUrl = downloadUrl;
            }

            internal Version Version { get; }
            internal string Source { get; }
            internal string DownloadUrl { get; }
        }

        internal PluginUpdater(PluginHost host, Version currentVersion, HttpMessageHandler handler = null)
        {
            _host = host;
            _currentVersion = currentVersion;
            _http = new HttpClient(handler ?? new HttpClientHandler
            {
                SslProtocols = System.Security.Authentication.SslProtocols.Tls12
            });
            _http.Timeout = Timeout.InfiniteTimeSpan;
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("Simulant/" + currentVersion);
            _http.DefaultRequestHeaders.CacheControl = new System.Net.Http.Headers.CacheControlHeaderValue
            {
                NoCache = true
            };
        }

        internal Task CheckAsync() => RunAsync(false);
        internal Task InstallAsync() => RunAsync(true);

        private async Task RunAsync(bool install)
        {
            if (!Enabled)
            {
                _host.LogRuntime($"{TcBuild.Describe(_currentVersion)}。已停用更新檢查與自動安裝（更新來源是原版，安裝後會覆蓋繁中版）；新版請到選單「更新 → 開啟發布頁面」手動下載。");
                return;
            }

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

            var release = install ? _pendingRelease : null;
            _pendingRelease = null;

            string Source() => $"（{release?.Source ?? "GitHub / 123 網盤"}）";
            string UpdatedMessage() => $"已從 {_currentVersion} 版本更新至 {release.Version} 版本{Source()}。外掛對遊戲版本敏感，如果涉及遊戲更新，建議重啟 ACT。";

            try
            {
                // 在调用线程取得 ACT 登记的原始路径；从字节加载的程序集没有 Location。
                var path = _host.PluginFilePath;
                if (release == null)
                    release = await CheckReleaseAsync().ConfigureAwait(false);

                _stop.Token.ThrowIfCancellationRequested();

                if (_installedRelease != null && release.Version <= _installedRelease.Version)
                {
                    release = _installedRelease;
                    _host.LogRuntime(UpdatedMessage());
                    return;
                }

                if (release.Version < _currentVersion || (!install && release.Version == _currentVersion))
                {
                    _host.LogRuntime($"當前版本 {_currentVersion}，暫無更新。{Source()}");
                    return;
                }

                if (!install)
                {
                    _pendingRelease = release;
                    if (!_host.Configuration.AutoInstallUpdates)
                    {
                        _host.LogWarning($"當前版本 {_currentVersion}，檢查到新版本 {release.Version}，請在左側選單中下載更新{Source()}");
                        return;
                    }
                }

                await DownloadAndReplaceAsync(release, path).ConfigureAwait(false);
                _pendingRelease = null;
                var message = UpdatedMessage();
                _host.LogRuntime(message);
                _host.ShowUpdateNotification(message);
            }
            catch (OperationCanceledException) when (_stop.IsCancellationRequested)
            {
            }
            catch (Exception error)
            {
                if (_stop.IsCancellationRequested)
                    return;

                if (release != null)
                    _host.LogWarning($"當前版本 {_currentVersion}，檢查到新版本 {release.Version}，但訪問 {release.Source} 下載失敗，請在左側選單中手動安裝更新{Source()}");
                else
                    _host.LogWarning($"從 GitHub 及 123 網盤嘗試獲取更新均失敗。{Source()}");

                _host.LogRuntime("更新失敗原因：" + error.Message);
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

        private async Task<Release> CheckReleaseAsync()
        {
            try
            {
                var tag = ParseReleaseTag(await GetTextAsync(ReleasesUrl).ConfigureAwait(false));
                return new Release(ParseVersion(Uri.UnescapeDataString(tag)), "GitHub", ReleasesUrl + "/download/" + tag + "/Simulant.dll");
            }
            catch (Exception) when (!_stop.IsCancellationRequested)
            {
                var version = ParseVersion(await GetTextAsync(FallbackVersionUrl).ConfigureAwait(false));
                return new Release(version, "123 網盤", FallbackDownloadUrl);
            }
        }

        private async Task<string> GetTextAsync(string url)
        {
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token))
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(15));

                using (var response = await _http.GetAsync(url, timeout.Token).ConfigureAwait(false))
                {
                    response.EnsureSuccessStatusCode();
                    return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                }
            }
        }

        private async Task DownloadAndReplaceAsync(Release release, string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                throw new IOException("未找到 ACT 登記的外掛檔案，無法確定更新位置。");

            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";

            try
            {
                using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token))
                {
                    timeout.CancelAfter(TimeSpan.FromMinutes(3));
                    using (var response = await _http.GetAsync(release.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false))
                    {
                        response.EnsureSuccessStatusCode();

                        using (var input = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                        using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                            await input.CopyToAsync(output, 81920, timeout.Token).ConfigureAwait(false);

                        if (response.Content.Headers.ContentLength.HasValue &&
                            new FileInfo(temporary).Length != response.Content.Headers.ContentLength.Value)
                            throw new InvalidDataException("下載的 DLL 長度不完整。");
                    }
                }

                var assembly = AssemblyName.GetAssemblyName(temporary);

                if (assembly.Name != "Simulant" || assembly.Version != release.Version)
                    throw new InvalidDataException("下載的 DLL 名稱或版本與釋出版本不符。");

                lock (_gate)
                {
                    _stop.Token.ThrowIfCancellationRequested();
                    // 同目录完整替换，不创建备份；失败时原文件仍可使用。
                    File.Replace(temporary, path, null);
                    _installedRelease = release;
                }
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
        }

        internal static string ParseReleaseTag(string html)
        {
            var match = Regex.Match(html, "href=[\"'](?:https://github\\.com)?/MnFeN/Simulant/releases/tag/([^\"'#?]+)[\"']",
                RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));

            if (!match.Success)
                throw new InvalidDataException("GitHub 釋出頁面沒有可識別的版本。");

            var tag = WebUtility.HtmlDecode(match.Groups[1].Value);
            ParseVersion(Uri.UnescapeDataString(tag));
            return tag;
        }

        internal static Version ParseVersion(string text)
        {
            var value = text.Trim().TrimStart('\uFEFF').Trim();

            if (value.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                value = value.Substring(1);

            if (!Version.TryParse(value, out var version))
                throw new InvalidDataException("更新版本號格式無效。");

            return new Version(version.Major, version.Minor, Math.Max(0, version.Build), Math.Max(0, version.Revision));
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
