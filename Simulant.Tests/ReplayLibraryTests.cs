using Simulant.SimReplay;
using System;
using System.IO;
using System.Linq;
using System.Text;
using Xunit;

namespace Simulant.Tests
{
    public sealed class ReplayLibraryTests : IDisposable
    {
        private readonly string _directory = Path.Combine(Path.GetTempPath(), "SimulantReplayLibrary-" + Guid.NewGuid().ToString("N"));

        public ReplayLibraryTests() => Directory.CreateDirectory(_directory);

        public void Dispose()
        {
            try
            {
                Directory.Delete(_directory, recursive: true);
            }
            catch
            { /* 暫存資料夾刪不掉不影響測試結果。 */
            }
        }

        private string Replay(string name, string folder = null)
        {
            var directory = folder == null ? _directory : Path.Combine(_directory, folder);
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, name);
            File.WriteAllText(path, "SIMREC\t1\n");
            return path;
        }

        [Fact]
        public void Failure_images_follow_keep_and_rename_without_changing_replay_contents()
        {
            var path = Replay("round.simrec");
            var bytes = File.ReadAllBytes(path);
            Directory.CreateDirectory(ReplayPictures.Folder(path));
            File.WriteAllText(ReplayPictures.Picture(path, 12.333333), "image");
            var kept = ReplayLibrary.Keep(_directory, path);
            Assert.True(File.Exists(ReplayPictures.Picture(kept, 12.3333)));
            Assert.False(Directory.Exists(ReplayPictures.Folder(path)));
            Directory.CreateDirectory(ReplayPictures.Folder(path));
            File.WriteAllText(ReplayPictures.Picture(path, 12.3333), "other");
            var restored = ReplayLibrary.Unkeep(_directory, kept);
            Assert.NotEqual(path, restored);
            Assert.Equal("image", File.ReadAllText(ReplayPictures.Picture(restored, 12.3333)));
            Assert.Equal("other", File.ReadAllText(ReplayPictures.Picture(path, 12.3333)));
            Assert.Equal(bytes, File.ReadAllBytes(restored));
        }

        [Fact]
        public void Pruning_only_removes_its_own_failure_images()
        {
            var path = Replay("round.simrec");
            var folder = ReplayPictures.Folder(path);
            Directory.CreateDirectory(folder);
            File.WriteAllText(ReplayPictures.Picture(path, 0), "image");
            File.WriteAllText(Path.Combine(folder, "other.jpg"), "unrelated");
            File.WriteAllText(Path.Combine(folder, "Simulant-failure-custom.jpg"), "unrelated");
            Assert.Equal(1, SimReplayFiles.Prune(_directory, 0));
            Assert.False(File.Exists(ReplayPictures.Picture(path, 0)));
            Assert.Equal(2, Directory.GetFiles(folder).Length);
        }

        [Fact]
        public void Failure_path_uses_recorded_precision_and_stays_beside_the_record()
        {
            var path = Replay("round.simrec");
            Assert.Equal(Path.Combine(_directory, "round", "Simulant-failure-123.1235.jpg"),
                ReplayPictures.Picture(path, 123.123456));
            Assert.False(Directory.Exists(ReplayPictures.Folder(path)));
        }

        [Fact]
        public void Keep_moves_the_replay_into_the_kept_folder()
        {
            var path = Replay("20261213-163432_1238_1.simrec");

            var kept = ReplayLibrary.Keep(_directory, path);

            Assert.Equal(Path.Combine(_directory, "Kept", "20261213-163432_1238_1.simrec"), kept);
            Assert.True(File.Exists(kept));
            Assert.False(File.Exists(path));
            Assert.True(ReplayLibrary.IsKept(_directory, kept));
            Assert.False(ReplayLibrary.IsKept(_directory, path));
        }

        [Fact]
        public void Keeping_an_already_kept_replay_leaves_it_in_place()
        {
            var path = Replay("20261213-163432_1238_1.simrec", "Kept");
            Assert.Equal(path, ReplayLibrary.Keep(_directory, path));
            Assert.True(File.Exists(path));
        }

        [Fact]
        public void Unkeep_moves_the_replay_back()
        {
            var path = Replay("20261213-163432_1238_1.simrec", "Kept");

            var back = ReplayLibrary.Unkeep(_directory, path);

            Assert.Equal(Path.Combine(_directory, "20261213-163432_1238_1.simrec"), back);
            Assert.True(File.Exists(back));
            Assert.False(File.Exists(path));
        }

        [Fact]
        public void Automatic_cleanup_never_deletes_kept_replays()
        {
            for (var i = 1; i <= 4; i++)
                Replay($"2026121{i}-000000_1238_1.simrec");
            Replay("20261201-000000_1238_1.simrec", "Kept");

            Assert.Equal(3, SimReplayFiles.Prune(_directory, 1));
            Assert.True(File.Exists(Path.Combine(_directory, "Kept", "20261201-000000_1238_1.simrec")));
            Assert.True(File.Exists(Path.Combine(_directory, "20261214-000000_1238_1.simrec")));
        }

        [Fact]
        public void List_includes_kept_replays_newest_first()
        {
            Replay("20261210-000000_1238_1.simrec");
            Replay("20261212-000000_1238_1.simrec");
            Replay("20261211-000000_1238_1.simrec", "Kept");
            File.WriteAllText(Path.Combine(_directory, "notes.txt"), "");

            var entries = ReplayLibrary.List(_directory);

            Assert.Equal(new[] { "20261212-000000_1238_1.simrec", "20261211-000000_1238_1.simrec", "20261210-000000_1238_1.simrec" },
                entries.Select(entry => entry.FileName).ToArray());
            Assert.Equal(new[] { false, true, false }, entries.Select(entry => entry.Kept).ToArray());
        }

        [Fact]
        public void List_of_a_missing_folder_is_empty()
            => Assert.Empty(ReplayLibrary.List(Path.Combine(_directory, "missing")));

        [Fact]
        public void Notes_are_kept_by_file_name_so_they_follow_a_kept_replay()
        {
            var path = Replay("20261213-163432_1238_1.simrec");
            var notes = ReplayNotes.Load(_directory);
            notes.Set("20261213-163432_1238_1.simrec", "光輪站錯");
            notes.Save(_directory, new[] { "20261213-163432_1238_1.simrec" });

            ReplayLibrary.Keep(_directory, path);

            Assert.Equal("光輪站錯", ReplayNotes.Load(_directory).Get("20261213-163432_1238_1.simrec"));
            var bytes = File.ReadAllBytes(Path.Combine(_directory, "notes.txt"));
            Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes.Take(3).ToArray());
        }

        [Fact]
        public void Notes_flatten_tabs_and_line_breaks()
        {
            var notes = ReplayNotes.Load(_directory);
            notes.Set("a.simrec", "  第一行\r\n第二行\t結尾  ");
            notes.Save(_directory, new[] { "a.simrec" });

            Assert.Equal("第一行 第二行 結尾", ReplayNotes.Load(_directory).Get("a.simrec"));
        }

        [Fact]
        public void An_empty_note_removes_the_entry()
        {
            var notes = ReplayNotes.Load(_directory);
            notes.Set("a.simrec", "備註");
            notes.Set("a.simrec", "   ");
            Assert.Null(notes.Get("a.simrec"));
        }

        [Fact]
        public void Saving_notes_drops_entries_of_replays_that_no_longer_exist()
        {
            var notes = ReplayNotes.Load(_directory);
            notes.Set("gone.simrec", "舊的");
            notes.Set("here.simrec", "新的");
            notes.Save(_directory, new[] { "here.simrec" });

            var loaded = ReplayNotes.Load(_directory);
            Assert.Null(loaded.Get("gone.simrec"));
            Assert.Equal("新的", loaded.Get("here.simrec"));
        }

        private string Summary(string territory, string result)
        {
            var builder = new StringBuilder();
            builder.AppendLine(SimReplayLines.Header());
            builder.AppendLine(SimReplayLines.HeaderEntry("territory", territory));
            if (result != null)
                builder.AppendLine(SimReplayLines.End(10, result, string.Empty));
            var path = Path.Combine(_directory, Guid.NewGuid().ToString("N") + ".simrec");
            File.WriteAllText(path, builder.ToString(), new UTF8Encoding(true));
            return path;
        }

        [Fact]
        public void Filter_shows_only_the_current_territory_unless_asked_for_all()
        {
            var other = ReplaySummary.Read(Summary("1238", "completed"));
            Assert.True(ReplayLibrary.Matches(other, kept: false, new ReplayListFilter(), 1238));
            Assert.False(ReplayLibrary.Matches(other, kept: false, new ReplayListFilter(), 1100));
            Assert.True(ReplayLibrary.Matches(other, kept: false, new ReplayListFilter { AllTerritories = true }, 1100));
        }

        [Fact]
        public void Filter_can_show_only_failed_or_only_kept_replays()
        {
            var failed = ReplaySummary.Read(Summary("1238", "failed"));
            var completed = ReplaySummary.Read(Summary("1238", "completed"));
            var unfinished = ReplaySummary.Read(Summary("1238", null));

            var onlyFailed = new ReplayListFilter { OnlyFailed = true };
            Assert.True(ReplayLibrary.Matches(failed, kept: false, onlyFailed, 1238));
            Assert.False(ReplayLibrary.Matches(completed, kept: false, onlyFailed, 1238));
            Assert.False(ReplayLibrary.Matches(unfinished, kept: false, onlyFailed, 1238));

            var onlyKept = new ReplayListFilter { OnlyKept = true };
            Assert.True(ReplayLibrary.Matches(completed, kept: true, onlyKept, 1238));
            Assert.False(ReplayLibrary.Matches(completed, kept: false, onlyKept, 1238));
        }
    }
}
