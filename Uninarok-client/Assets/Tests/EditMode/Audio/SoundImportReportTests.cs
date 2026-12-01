using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using Uninarok.Audio.Editor;
using Uninarok.Audio.Testing;

namespace Uninarok.Audio.Tests
{
    // T7.13: the sound import report (SPEC-0013 FR-1, FR-2).
    public sealed class SoundImportReportTests
    {
        static SoundReportWav Wav(string path, long before, long after, SoundBucket bucket, bool readable = true) =>
            new SoundReportWav(path, before, after, bucket, readable);

        static int Count(string text, string needle)
        {
            int n = 0, i = 0;
            while ((i = text.IndexOf(needle, i, System.StringComparison.Ordinal)) >= 0) { n++; i += needle.Length; }
            return n;
        }

        [Test]
        public void CountsPerFolder_FR1()
        {
            var text = SoundImportReport.Format(new SoundImportReportInput
            {
                Wavs = new[]
                {
                    Wav("Assets/Audio/Effect/a.wav", 10, 10, SoundBucket.Short),
                    Wav("Assets/Audio/Effect/b.wav", 10, 10, SoundBucket.Short),
                    Wav("Assets/Audio/Effect/sub/c.wav", 10, 10, SoundBucket.Short),
                    Wav("Assets/Audio/root.wav", 10, 10, SoundBucket.Short),
                    Wav("Assets/Audio/Other/d.wav", 10, 10, SoundBucket.Short),
                }
            });
            StringAssert.Contains("Wavs per folder (5 total)", text);
            StringAssert.Contains("  Effect: 3\n", text);
            StringAssert.Contains("  Other: 1\n", text);
            StringAssert.Contains("  (root): 1\n", text);
        }

        [Test]
        public void CuesMadeAndKept_FR1()
        {
            var text = SoundImportReport.Format(new SoundImportReportInput { CuesMade = 3, CuesKept = 12 });
            StringAssert.Contains("Cues: 3 made, 12 kept", text);
        }

        [Test]
        public void SizeBeforeAndAfter_FR1()
        {
            var text = SoundImportReport.Format(new SoundImportReportInput
            {
                Wavs = new[]
                {
                    Wav("Assets/Audio/a.wav", 2048, 1024, SoundBucket.Short),
                    Wav("Assets/Audio/b.wav", 1024 * 1024, 512 * 1024, SoundBucket.Long),
                    Wav("Assets/Audio/bad.wav", 4096, 0, SoundBucket.Long, readable: false),
                }
            });
            // before counts every file, after only the readable ones: 2048 + 1 MB + 4096 = 1.01 MB; 1 KB + 512 KB = 513.0 KB
            StringAssert.Contains("Size: 1.01 MB before import, 513.0 KB after import", text);
        }

        [Test]
        public void BucketCountAndMemory_FR2()
        {
            var text = SoundImportReport.Format(new SoundImportReportInput
            {
                Wavs = new[]
                {
                    Wav("Assets/Audio/a.wav", 100, 2048, SoundBucket.Short),
                    Wav("Assets/Audio/b.wav", 100, 2048, SoundBucket.Short),
                    Wav("Assets/Audio/c.wav", 100, 300, SoundBucket.Long),
                }
            });
            StringAssert.Contains("Short (uncompressed): 2 clips, 4.0 KB", text);
            StringAssert.Contains("Long (compressed): 1 clips, 300 B", text);
        }

        [Test]
        public void UnreadableAndUnsupported_ListedOnceEach_FR1()
        {
            var text = SoundImportReport.Format(new SoundImportReportInput
            {
                Wavs = new[]
                {
                    Wav("Assets/Audio/Effect/bad.wav", 5, 0, SoundBucket.Long, readable: false),
                    Wav("Assets/Audio/Effect/bad.wav", 5, 0, SoundBucket.Long, readable: false),
                },
                Unsupported = new[] { "Assets/Audio/notes.txt", "Assets/Audio/notes.txt" }
            });
            StringAssert.Contains("Unreadable sounds (1)\n  Assets/Audio/Effect/bad.wav\n", text);
            StringAssert.Contains("Unsupported files (1)\n  Assets/Audio/notes.txt\n", text);
            Assert.AreEqual(1, Count(text, "notes.txt"));
        }

        [Test]
        public void CuesWithoutWav_FR1()
        {
            var text = SoundImportReport.Format(new SoundImportReportInput
            {
                CuesWithoutWav = new[] { "Assets/Audio/gone.wav.asset" }
            });
            StringAssert.Contains("Cues without a wav (1)\n  Assets/Audio/gone.wav.asset\n", text);
        }

        [Test]
        public void MissingNames_OnceEach_FR1()
        {
            var text = SoundImportReport.Format(new SoundImportReportInput
            {
                MissingNames = new[] { "spore_move.wav", "spore_move.wav", "alpha.wav" }
            });
            StringAssert.Contains("Asked and missing names (2)\n  alpha.wav\n  spore_move.wav\n", text);
        }

        [Test]
        public void EmptyInput_ListsNoneAndNoBgm_FR1()
        {
            var text = SoundImportReport.Format(new SoundImportReportInput());
            StringAssert.Contains("Wavs per folder (0 total)\n  none\n", text);
            StringAssert.Contains("Unreadable sounds (0)\n  none\n", text);
            StringAssert.DoesNotContain("BGM", text);
        }

        [Test]
        public void SameState_SameText_FR1()
        {
            SoundImportReportInput Make(bool reversed)
            {
                var wavs = new List<SoundReportWav>
                {
                    Wav("Assets/Audio/Effect/a.wav", 10, 20, SoundBucket.Short),
                    Wav("Assets/Audio/Other/b.wav", 30, 40, SoundBucket.Long),
                    Wav("Assets/Audio/Effect/bad.wav", 5, 0, SoundBucket.Long, readable: false),
                };
                var names = new List<string> { "b.wav", "a.wav" };
                if (reversed) { wavs.Reverse(); names.Reverse(); }
                return new SoundImportReportInput { Wavs = wavs, MissingNames = names, CuesMade = 1, CuesKept = 2 };
            }

            Assert.AreEqual(SoundImportReport.Format(Make(false)), SoundImportReport.Format(Make(true)));
            Assert.AreEqual(SoundImportReport.Format(Make(false)), SoundImportReport.Format(Make(false)));
        }

        // The project reader: a fixture wav and a stray text file are found, a wav under BGM is not.
        [Test]
        public void Gather_ReadsFixtures_ExcludesBgm_FR1()
        {
            const string bgmFolder = "Assets/Audio/BGM/__soundtests";
            bool bgmParentExisted = AssetDatabase.IsValidFolder("Assets/Audio/BGM");
            try
            {
                string wav = WavFixture.Write("report/a.wav", 0.5);
                string txt = Path.GetDirectoryName(wav).Replace('\\', '/') + "/notes.txt";
                File.WriteAllText(txt, "x");
                Directory.CreateDirectory(bgmFolder);
                File.Copy(wav, bgmFolder + "/music.wav", true);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                var sync = new SoundSyncResult(new string[0], 0, new string[0], new string[0], 0, false);
                var input = SoundImportReport.Gather(sync);

                Assert.IsTrue(input.Wavs.Any(w => w.Path == wav && w.Readable && w.BytesBefore > 0));
                CollectionAssert.Contains(input.Unsupported, txt);
                Assert.IsFalse(input.Wavs.Any(w => w.Path.Contains("/BGM/")));
                Assert.IsFalse(input.Unsupported.Any(p => p.Contains("/BGM/")));
                StringAssert.DoesNotContain("music.wav", SoundImportReport.Format(input));
            }
            finally
            {
                WavFixture.DeleteAll();
                if (AssetDatabase.IsValidFolder(bgmFolder)) AssetDatabase.DeleteAsset(bgmFolder);
                else if (Directory.Exists(bgmFolder)) Directory.Delete(bgmFolder, true);
                if (File.Exists(bgmFolder + ".meta")) File.Delete(bgmFolder + ".meta");
                if (!bgmParentExisted && AssetDatabase.IsValidFolder("Assets/Audio/BGM")) AssetDatabase.DeleteAsset("Assets/Audio/BGM");
                AssetDatabase.Refresh();
            }
        }
    }
}
