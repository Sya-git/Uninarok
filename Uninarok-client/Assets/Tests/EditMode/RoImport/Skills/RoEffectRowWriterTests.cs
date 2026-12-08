using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using Uninarok.Effects;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Skills;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.RoImport.Editor.Skills;

namespace Uninarok.RoImport.Tests
{
    /// <summary>SPEC-0014 FR-11, FR-4 (PLAN-0014 4.8): os assets das linhas, em raízes temporárias e com fonte sintética.</summary>
    public class RoEffectRowWriterTests
    {
        const string Imported = "/effect/texture/effect/_imported/";

        static readonly string[] Lines =
        {
            "part\t7\t3D\tfile=effect\\a.bmp;duration=500",
            "part\t7\t2D\tduration=300",
            "ring\t7\tduration=500",
            "spr\t15\tparticle1\t1\t-",
            "func\t92\tquake\t100\t400",
            "cast\t1\t7",
        };

        static readonly string[] Assets =
        {
            "7/0.part.asset", "7/1.part.asset", "7/0.ring.asset", "15/0.spr.asset", "92/0.shake.asset",
        };

        string _temp, _data, _ledger, _effects;
        RoOutputRoots _roots;

        [SetUp]
        public void SetUp()
        {
            _roots = RoImportTestRoot.Create();
            _temp = Path.Combine(Path.GetTempPath(), "RoEffectRowWriterTests", Guid.NewGuid().ToString("N"));
            _data = Path.Combine(_temp, "data");
            _ledger = Path.Combine(_temp, "ledger");
            string copy = Path.Combine(_temp, "copy");
            _effects = Path.Combine(copy, "src", "fx", "effects.txt");
            Directory.CreateDirectory(Path.Combine(_data, "texture", "effect"));
            Directory.CreateDirectory(_ledger);
            Directory.CreateDirectory(Path.GetDirectoryName(_effects));
            File.Copy(Path.Combine(RoFolderSourceTests.FixtureRoot, "texture", "a.bmp"), Path.Combine(_data, "texture", "effect", "a.bmp"));
            File.WriteAllText(Path.Combine(copy, "LICENSE-MIT"), "texto MIT de teste");
            File.WriteAllText(Path.Combine(copy, "LICENSE-APACHE"), "texto Apache de teste");
        }

        [TearDown]
        public void TearDown()
        {
            RoImportTestRoot.Delete();
            if (Directory.Exists(_temp)) Directory.Delete(_temp, true);
        }

        RoImportContext Context() =>
            new RoImportContext(new RoFolderSource(_data), _roots, _ledger) { EffectsTxtPath = _effects };

        static RoEffectsTxt Source(params string[] lines) => RoEffectsTxt.Parse(string.Join("\n", lines), "abc123");

        // Uma execução completa, como o importador: escreve e salva os ledgers.
        RoEffectRowWriteResult Run(RoEffectsTxt source, out RoImportContext ctx)
        {
            ctx = Context();
            var result = RoEffectRowWriter.Write(ctx, source, true);
            ctx.SaveLedgers();
            return result;
        }

        string Output(string relative) => _roots.Art + Imported + relative;

        bool Exists(string relative) => File.Exists(RoImportTestRoot.FullPath(Output(relative)));

        EffectAsset Load(string relative) => AssetDatabase.LoadAssetAtPath<EffectAsset>(Output(relative));

        string LedgerText() => File.ReadAllText(Path.Combine(_ledger, "effectrow.json"));

        [Test]
        public void EveryRow_GetsOneAssetAtItsKeyPath_AndALedgerEntry()
        {
            var result = Run(Source(Lines), out var ctx);

            Assert.That(result.Rows, Is.EqualTo(5));
            Assert.That(result.Written, Is.EqualTo(5));
            Assert.That(result.Unchanged, Is.Zero);
            Assert.That(result.Removed, Is.Zero);
            Assert.That(result.MissingTextures, Is.Zero);
            foreach (string asset in Assets)
                Assert.That(Load(asset), Is.Not.Null, asset);
            Assert.That(Load("7/0.part.asset").Path, Is.EqualTo("texture/effect/_imported/7/0.part"));
            Assert.That(Load("7/0.part.asset").Textures.Single(), Is.Not.Null);
            Assert.That(ctx.Ledger("effectrow").Entries.Count(), Is.EqualTo(5));
            Assert.That(LedgerText(), Does.Contain("effects.txt#texture/effect/_imported/7/0.part"));
            Assert.That(LedgerText(), Does.Contain("texture/effect/a.bmp"));
        }

        [Test]
        public void ASecondRun_WritesNothing()
        {
            Run(Source(Lines), out _);
            var stamps = Assets.Select(a => File.GetLastWriteTimeUtc(RoImportTestRoot.FullPath(Output(a)))).ToArray();
            string ledger = LedgerText();

            var result = Run(Source(Lines), out var ctx);

            Assert.That(result.Written, Is.Zero);
            Assert.That(result.Unchanged, Is.EqualTo(5));
            Assert.That(result.Removed, Is.Zero);
            Assert.That(Assets.Select(a => File.GetLastWriteTimeUtc(RoImportTestRoot.FullPath(Output(a)))), Is.EqualTo(stamps));
            Assert.That(LedgerText(), Is.EqualTo(ledger));
            Assert.That(ctx.Report.Issues, Is.Empty);
        }

        [Test]
        public void AChangedLineRevisionOrTexture_IsWrittenAgain_InPlace()
        {
            Run(Source(Lines), out _);
            string guid = AssetDatabase.AssetPathToGUID(Output("7/1.part.asset"));

            var lines = Lines.ToArray();
            lines[1] = "part\t7\t2D\tduration=900";
            var changedLine = Run(Source(lines), out _);
            File.Copy(Path.Combine(RoFolderSourceTests.FixtureRoot, "texture", "KEY8.BMP"), Path.Combine(_data, "texture", "effect", "a.bmp"), true);
            var changedTexture = Run(Source(lines), out _);
            var changedRevision = Run(RoEffectsTxt.Parse(string.Join("\n", lines), "def456"), out _);

            Assert.That(changedLine.Written, Is.EqualTo(1));
            Assert.That(Load("7/1.part.asset").Row.Duration.Min, Is.EqualTo(900f));
            Assert.That(AssetDatabase.AssetPathToGUID(Output("7/1.part.asset")), Is.EqualTo(guid));
            // O hash da linha 7/0 mudou, mas o asset só guarda a referência à textura: nada nele difere.
            Assert.That(changedTexture.Written, Is.Zero);
            Assert.That(changedRevision.Written, Is.EqualTo(5));
        }

        [Test]
        public void ARemovedLine_RemovesItsOrphanAssetAndEntry()
        {
            Run(Source(Lines), out _);
            string handMade = RoImportTestRoot.FullPath(Output("7/hand.txt"));
            File.WriteAllText(handMade, "fora do ledger");

            var result = Run(Source(Lines.Where((_, i) => i != 1 && i != 4).ToArray()), out var ctx);

            Assert.That(result.Removed, Is.EqualTo(2));
            Assert.That(Exists("7/1.part.asset"), Is.False);
            Assert.That(Exists("92/0.shake.asset"), Is.False);
            Assert.That(Directory.Exists(RoImportTestRoot.FullPath(Output("92"))), Is.False, "a pasta vazia sai junto");
            Assert.That(Exists("7/0.part.asset"), Is.True);
            Assert.That(File.Exists(handMade), Is.True, "só sai o que o ledger lista");
            Assert.That(ctx.Ledger("effectrow").Entries.Count(), Is.EqualTo(3));
            Assert.That(LedgerText(), Does.Not.Contain("_imported/92/"));
        }

        [Test]
        public void TheNotice_HoldsTheRevisionAndTheLicensesOfTheCopy()
        {
            Run(Source(Lines), out var ctx);

            string notice = File.ReadAllText(RoImportTestRoot.FullPath(Output("NOTICE-rustnarok.txt")));
            Assert.That(notice, Does.Contain("abc123"));
            Assert.That(notice, Does.Contain("texto MIT de teste"));
            Assert.That(notice, Does.Contain("texto Apache de teste"));
            Assert.That(ctx.Report.Issues, Is.Empty);
        }

        [Test]
        public void WithoutWrite_ItOnlyCounts()
        {
            var ctx = Context();

            var result = RoEffectRowWriter.Write(ctx, Source(Lines), false);
            ctx.SaveLedgers();

            Assert.That(result.Rows, Is.EqualTo(5));
            Assert.That(result.Written, Is.EqualTo(5));
            Assert.That(Directory.Exists(RoImportTestRoot.FullPath(_roots.Art + "/effect")), Is.False, "nem asset, nem textura, nem aviso");
            Assert.That(LedgerText(), Does.Not.Contain("effects.txt#"));
        }

        [Test]
        public void WithoutWrite_AnOrphanIsCountedAndKept()
        {
            Run(Source(Lines), out _);
            string ledger = LedgerText();

            var ctx = Context();
            var result = RoEffectRowWriter.Write(ctx, Source(Lines.Take(4).ToArray()), false);
            ctx.SaveLedgers();

            Assert.That(result.Removed, Is.EqualTo(1));
            Assert.That(result.Unchanged, Is.EqualTo(4));
            Assert.That(Exists("92/0.shake.asset"), Is.True);
            Assert.That(LedgerText(), Is.EqualTo(ledger));
        }

        [Test]
        public void AMissingTexture_IsCountedAndWarnedOnEveryRun()
        {
            var source = Source("ring\t7\ttextureName=ring_blue");

            var first = Run(source, out var firstContext);
            var second = Run(source, out var secondContext);

            Assert.That(first.MissingTextures, Is.EqualTo(1));
            Assert.That(second.MissingTextures, Is.EqualTo(1));
            Assert.That(second.Written, Is.Zero);
            Assert.That(firstContext.Report.Issues.Count(i => i.Code == RoIssueCode.TextureMissing), Is.EqualTo(1));
            Assert.That(secondContext.Report.Issues.Count(i => i.Code == RoIssueCode.TextureMissing), Is.EqualTo(1));
        }
    }
}
