using Simulant.Core;
using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace Simulant.Tests
{
    public class TcReleaseTests
    {
        private const string Label = "0.5.0-tc.15";
        private static readonly string AnyHash = new string('a', 64);

        private static string Json(string tag = "v" + Label, string name = "Simulant-TC-" + Label + ".zip",
            string url = "https://github.com/lancepokaiwang/Simulant/releases/download/v" + Label + "/Simulant-TC-" + Label + ".zip",
            string digest = null)
            => "{\"tag_name\":\"" + tag + "\",\"body\":\"說明\",\"assets\":[{\"name\":\"other.txt\"},{\"name\":\"" + name +
               "\",\"browser_download_url\":\"" + url + "\",\"digest\":\"" + (digest ?? "sha256:" + AnyHash) + "\"}]}";

        [Fact]
        public void Parse_reads_a_tc_release()
        {
            var release = TcRelease.Parse(Json());
            Assert.Equal(Label, release.Label);
            Assert.Equal(new Version(0, 5, 0, 0), release.Upstream);
            Assert.Equal(15, release.Revision);
            Assert.Equal(AnyHash, release.Sha256);
        }

        [Theory]
        [InlineData(14, true)]
        [InlineData(9, true)]
        [InlineData(15, false)]
        [InlineData(100, false)]
        public void IsNewerThan_compares_the_tc_revision_as_a_number(int current, bool expected)
            => Assert.Equal(expected, TcRelease.Parse(Json()).IsNewerThan(current, 0));

        private static TcRelease Release(string label) => TcRelease.Parse(Json("v" + label, "Simulant-TC-" + label + ".zip",
            "https://github.com/lancepokaiwang/Simulant/releases/download/v" + label + "/Simulant-TC-" + label + ".zip"));

        [Theory]
        [InlineData("0.5.0-tc.15.1", 15, 0, true)]
        [InlineData("0.5.0-tc.15.1", 15, 1, false)]
        [InlineData("0.5.0-tc.15.10", 15, 9, true)]
        [InlineData("0.5.0-tc.15", 15, 1, false)]
        [InlineData("0.5.0-tc.16", 15, 1, true)]
        [InlineData("0.5.0-tc.15.1", 16, 0, false)]
        public void IsNewerThan_compares_small_releases_after_the_revision(string label, int revision, int patch, bool expected)
        {
            var release = Release(label);
            Assert.Equal(label, release.Label);
            Assert.Equal(expected, release.IsNewerThan(revision, patch));
        }

        [Theory]
        [InlineData("0.5.0-tc.15.0")]
        [InlineData("0.5.0-tc.15.1.1")]
        [InlineData("0.5.0-tc.15.")]
        public void Parse_rejects_malformed_small_release_labels(string label)
            => Assert.Throws<InvalidDataException>(() => Release(label));

        [Fact]
        public void Parse_rejects_releases_that_are_not_verifiable_tc_packages()
        {
            Assert.Throws<InvalidDataException>(() => TcRelease.Parse(Json(tag: "v0.6.0.0")));
            Assert.Throws<InvalidDataException>(() => TcRelease.Parse(Json(name: "Simulant.dll")));
            Assert.Throws<InvalidDataException>(() => TcRelease.Parse(Json(url: "https://github.com/MnFeN/Simulant/releases/download/v1/x.zip")));
            Assert.Throws<InvalidDataException>(() => TcRelease.Parse(Json(digest: "")));
            Assert.Throws<InvalidDataException>(() => TcRelease.Parse("{}"));
        }

        private static string Hash(byte[] data)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "");
        }

        private static byte[] Package(byte[] dll, string info)
        {
            using (var stream = new MemoryStream())
            {
                using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
                {
                    using (var entry = zip.CreateEntry("Simulant.dll").Open())
                        entry.Write(dll, 0, dll.Length);
                    using (var writer = new StreamWriter(zip.CreateEntry("版本資訊.txt").Open(), new UTF8Encoding(true)))
                        writer.Write(info);
                }
                return stream.ToArray();
            }
        }

        private static string Info(byte[] dll, string label = Label)
            => "仿生石（Simulant）繁中版 " + label + " build 1020\r\nSimulant.dll SHA-256：" + Hash(dll) + "\r\n";

        private static void Rejects(byte[] package, string digest, string reason)
        {
            var target = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                var release = TcRelease.Parse(Json(digest: "sha256:" + digest));
                var error = Assert.Throws<InvalidDataException>(() => release.ExtractDll(package, target));
                Assert.Contains(reason, error.Message);
            }
            finally
            {
                File.Delete(target);
            }
        }

        [Fact]
        public void ExtractDll_rejects_a_package_that_differs_from_the_published_hash()
        {
            var dll = new byte[] { 1, 2, 3 };
            Rejects(Package(dll, Info(dll)), AnyHash, "SHA-256");
        }

        [Fact]
        public void ExtractDll_rejects_a_dll_that_does_not_match_the_version_info()
        {
            var dll = new byte[] { 1, 2, 3 };
            var wrongLabel = Package(dll, Info(dll, "0.5.0-tc.14"));
            Rejects(wrongLabel, Hash(wrongLabel), "版本資訊不符");
            var wrongDll = Package(dll, Info(new byte[] { 9 }));
            Rejects(wrongDll, Hash(wrongDll), "版本資訊不符");
        }

        [Fact]
        public void ExtractDll_rejects_another_assembly()
        {
            var dll = File.ReadAllBytes(typeof(TcReleaseTests).Assembly.Location);
            var package = Package(dll, Info(dll));
            Rejects(package, Hash(package), "名稱或版本");
        }
    }
}
