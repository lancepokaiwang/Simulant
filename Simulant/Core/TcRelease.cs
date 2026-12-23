using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Simulant.Core
{
    /// <summary>
    /// 繁中服分支新增（更新功能）：GitHub 上一個繁中版的發布，以及發布包的核對。
    /// 發布包由 make-release.ps1 製作，檔名、版本資訊.txt 的內容要和這裡一致。
    /// </summary>
    internal sealed class TcRelease
    {
        /// <summary>最新的正式發布（GitHub 不會把草稿與預先發布版算進來）。</summary>
        internal const string LatestUrl = "https://api.github.com/repos/lancepokaiwang/Simulant/releases/latest";

        /// <summary>發布包的大小上限，避免異常回應占滿記憶體。目前約 4 MB。</summary>
        internal const int MaxPackageBytes = 64 * 1024 * 1024;

        private const string DllName = "Simulant.dll";
        private const string InfoName = "版本資訊.txt";

        private TcRelease(string label, Version upstream, int revision, int patch, string downloadUrl, string sha256)
        {
            Label = label;
            Upstream = upstream;
            Revision = revision;
            Patch = patch;
            DownloadUrl = downloadUrl;
            Sha256 = sha256;
        }

        /// <summary>繁中版編號，例如「0.5.0-tc.15」。</summary>
        internal string Label { get; }
        internal Version Upstream { get; }
        internal int Revision { get; }
        /// <summary>小版本序號，標籤沒有寫時是 0。</summary>
        internal int Patch { get; }
        internal string DownloadUrl { get; }
        internal string Sha256 { get; }

        /// <summary>發布序號不隨原版版本歸零，所以只比序號，相同時再比小版本。build 號不參與比較。</summary>
        internal bool IsNewerThan(int revision, int patch)
            => Revision != revision ? Revision > revision : Patch > patch;

        /// <summary>讀 GitHub 的發布資料。標籤、檔名、下載位置或雜湊不符合繁中版的格式時丟出例外。</summary>
        internal static TcRelease Parse(string json)
        {
            ReleaseData data;
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                data = (ReleaseData)new DataContractJsonSerializer(typeof(ReleaseData)).ReadObject(stream);

            var tag = data?.Tag ?? string.Empty;
            var match = Regex.Match(tag, @"\Av((\d{1,5}\.\d{1,5}\.\d{1,5}(?:\.\d{1,5})?)-tc\.(\d{1,6})(?:\.([1-9]\d{0,5}))?)\z");
            if (!match.Success)
                throw new InvalidDataException("GitHub 最新發布的標籤不是繁中版的格式：" + tag);

            var label = match.Groups[1].Value;
            var version = Version.Parse(match.Groups[2].Value);
            var fileName = "Simulant-TC-" + label + ".zip";
            var asset = data.Assets?.FirstOrDefault(item => item?.Name == fileName);
            if (asset == null)
                throw new InvalidDataException("GitHub 的 " + label + " 沒有附上 " + fileName + "。");

            var url = TcBuild.ReleasesUrl + "/download/" + tag + "/" + fileName;
            if (asset.Url != url)
                throw new InvalidDataException("發布檔的下載位置不是繁中版的發布頁面。");

            var digest = Regex.Match(asset.Digest ?? string.Empty, @"\Asha256:([0-9a-fA-F]{64})\z");
            if (!digest.Success)
                throw new InvalidDataException("GitHub 沒有提供發布檔的 SHA-256，無法核對。");

            return new TcRelease(label, new Version(version.Major, version.Minor, version.Build, Math.Max(0, version.Revision)),
                int.Parse(match.Groups[3].Value), match.Groups[4].Success ? int.Parse(match.Groups[4].Value) : 0, url, digest.Groups[1].Value);
        }

        /// <summary>核對下載的發布包，把裡面的 Simulant.dll 寫到指定的新檔案。任何一項不符就丟出例外。</summary>
        internal void ExtractDll(byte[] package, string target)
        {
            if (!HashMatches(package, Sha256))
                throw new InvalidDataException("下載的發布包與 GitHub 提供的 SHA-256 不符。");

            byte[] dll;
            string info;
            using (var archive = new ZipArchive(new MemoryStream(package), ZipArchiveMode.Read))
            {
                dll = ReadEntry(archive, DllName);
                info = Encoding.UTF8.GetString(ReadEntry(archive, InfoName)).TrimStart('\uFEFF');
            }

            // 版本資訊寫著這個 DLL 是哪一版、雜湊是多少，兩者都要對得上。
            var version = Regex.Match(info, @"\A[^\r\n]*繁中版 ([^\s]+)");
            var hash = Regex.Match(info, @"Simulant\.dll SHA-256：([0-9a-fA-F]{64})");
            if (!version.Success || version.Groups[1].Value != Label || !hash.Success || !HashMatches(dll, hash.Groups[1].Value))
                throw new InvalidDataException("發布包裡的 Simulant.dll 與版本資訊不符。");

            using (var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                output.Write(dll, 0, dll.Length);

            var assembly = AssemblyName.GetAssemblyName(target);
            if (assembly.Name != "Simulant" || assembly.Version != Upstream)
                throw new InvalidDataException("下載的 DLL 名稱或版本與發布版本不符。");
        }

        private static byte[] ReadEntry(ZipArchive archive, string name)
        {
            var entry = archive.GetEntry(name) ?? throw new InvalidDataException("發布包裡沒有 " + name + "。");
            if (entry.Length > MaxPackageBytes)
                throw new InvalidDataException("發布包裡的 " + name + " 大小異常。");
            using (var input = entry.Open())
            using (var output = new MemoryStream())
            {
                input.CopyTo(output);
                return output.ToArray();
            }
        }

        private static bool HashMatches(byte[] data, string expected)
        {
            using (var sha = SHA256.Create())
                return string.Equals(BitConverter.ToString(sha.ComputeHash(data)).Replace("-", string.Empty), expected,
                    StringComparison.OrdinalIgnoreCase);
        }

        [DataContract]
        private sealed class ReleaseData
        {
            [DataMember(Name = "tag_name")] public string Tag { get; set; }
            [DataMember(Name = "assets")] public AssetData[] Assets { get; set; }
        }

        [DataContract]
        private sealed class AssetData
        {
            [DataMember(Name = "name")] public string Name { get; set; }
            [DataMember(Name = "browser_download_url")] public string Url { get; set; }
            [DataMember(Name = "digest")] public string Digest { get; set; }
        }
    }
}
