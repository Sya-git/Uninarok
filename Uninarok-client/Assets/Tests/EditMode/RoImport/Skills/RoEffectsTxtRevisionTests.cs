using System;
using System.IO;
using NUnit.Framework;
using Uninarok.RoImport.Core.Skills;

namespace Uninarok.RoImport.Tests
{
    /// <summary>SPEC-0014 FR-11 (PLAN-0014 4.8): revisão da cópia local e <c>RoEffectsTxt.Load</c>, em pasta temporária.</summary>
    public class RoEffectsTxtRevisionTests
    {
        const string Hash = "0123456789abcdef0123456789abcdef01234567";
        const string OtherHash = "fedcba9876543210fedcba9876543210fedcba98";

        string _temp, _copy, _effects;

        [SetUp]
        public void SetUp()
        {
            _temp = Path.Combine(Path.GetTempPath(), "uninarok-effects-" + Guid.NewGuid().ToString("N"));
            _copy = Path.Combine(_temp, "rustnarok-client");
            _effects = Path.Combine(_copy, "src", "fx", "effects.txt");
            Write(_effects, "length\t10\t60\n");
        }

        [TearDown]
        public void TearDown() => Directory.Delete(_temp, true);

        static void Write(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text);
        }

        void WriteCopy(string relative, string text) => Write(Path.Combine(_copy, relative), text);

        [Test]
        public void LooseRef_IsRead()
        {
            WriteCopy(".git/HEAD", "ref: refs/heads/main\n");
            WriteCopy(".git/refs/heads/main", Hash + "\n");
            WriteCopy(".git/packed-refs", OtherHash + " refs/heads/main\n");

            Assert.AreEqual(Hash, RoEffectsTxtRevision.Read(_effects));
        }

        [Test]
        public void PackedRef_IsRead()
        {
            WriteCopy(".git/HEAD", "ref: refs/heads/main\n");
            WriteCopy(".git/packed-refs",
                "# pack-refs with: peeled fully-peeled sorted\n"
                + OtherHash + " refs/heads/other\n"
                + Hash + " refs/heads/main\n"
                + "^" + OtherHash + "\n");

            Assert.AreEqual(Hash, RoEffectsTxtRevision.Read(_effects));
        }

        [Test]
        public void DetachedHead_IsTheCommit()
        {
            WriteCopy(".git/HEAD", Hash + "\n");

            Assert.AreEqual(Hash, RoEffectsTxtRevision.Read(_effects));
        }

        [Test]
        public void WithoutGit_ReadsRevisionFile()
        {
            WriteCopy("REVISION", "v1.2-snapshot\n");

            Assert.AreEqual("v1.2-snapshot", RoEffectsTxtRevision.Read(_effects));
        }

        [Test]
        public void UnresolvedRef_FallsBackToRevisionFileThenUnknown()
        {
            WriteCopy(".git/HEAD", "ref: refs/heads/gone\n");
            Assert.AreEqual("unknown", RoEffectsTxtRevision.Read(_effects));

            WriteCopy("REVISION", Hash);
            Assert.AreEqual(Hash, RoEffectsTxtRevision.Read(_effects));
        }

        [Test]
        public void RepositoryAboveTheCopyRoot_IsNotRead()
        {
            Write(Path.Combine(_temp, ".git", "HEAD"), OtherHash);

            Assert.AreEqual("unknown", RoEffectsTxtRevision.Read(_effects));
        }

        [Test]
        public void Load_ParsesTheFileWithTheCopyRevision()
        {
            WriteCopy(".git/HEAD", Hash);

            RoEffectsTxt source = RoEffectsTxt.Load(_effects);

            Assert.AreEqual(Hash, source.Revision);
            Assert.AreEqual(60, source.LengthTicks[10]);
        }

        [Test]
        public void Load_MissingFileIsNull()
        {
            Assert.IsNull(RoEffectsTxt.Load(Path.Combine(_copy, "src", "fx", "missing.txt")));
            Assert.IsNull(RoEffectsTxt.Load(Path.Combine(_temp, "no-copy", "effects.txt")));
        }
    }
}
