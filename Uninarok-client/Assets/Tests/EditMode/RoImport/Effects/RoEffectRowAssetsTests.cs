using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Uninarok.Effects;
using Uninarok.RoImport.Core.Effects;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Effects;
using Uninarok.RoImport.Editor.Pipeline;

namespace Uninarok.RoImport.Tests.Effects
{
    /// <summary>
    /// SPEC-0012 FR-12, FR-14 (PLAN-0012 4.13): o asset de uma linha do <c>effects.txt</c>, montado em memória. As linhas
    /// são inventadas aqui e as texturas são os BMPs de fixture dos testes de textura.
    /// </summary>
    public class RoEffectRowAssetsTests
    {
        const string Revision = "5f860af0123456789abcdef0123456789abcdef0";

        string _temp, _data, _ledger;
        RoOutputRoots _roots;

        [SetUp]
        public void SetUp()
        {
            _roots = RoImportTestRoot.Create();
            _temp = Path.Combine(Path.GetTempPath(), "RoEffectRowAssetsTests", Guid.NewGuid().ToString("N"));
            _data = Path.Combine(_temp, "data");
            _ledger = Path.Combine(_temp, "ledger");
            Directory.CreateDirectory(_data);
            Directory.CreateDirectory(_ledger);
        }

        [TearDown]
        public void TearDown()
        {
            RoImportTestRoot.Delete();
            if (Directory.Exists(_temp)) Directory.Delete(_temp, true);
        }

        void PutTexture(string relative, string fixture)
        {
            string full = Path.Combine(_data, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.Copy(Path.Combine(RoFolderSourceTests.FixtureRoot, "texture", fixture), full);
        }

        RoImportContext Context() => new RoImportContext(new RoFolderSource(_data), _roots, _ledger);

        static RoEffectRow Row(string line, int index = 0)
        {
            Assert.That(RoEffectRowParser.TryParseLine(line, 12, out var row, out string error), Is.True, error);
            row.Index = index;
            return row;
        }

        static EffectAsset Build(RoImportContext ctx, string line, int index = 0) =>
            RoEffectRowAssets.Build(ctx, Row(line, index), Revision, ctx.Report);

        [Test]
        public void APartRow_GetsItsKindKeyAndData()
        {
            var asset = Build(Context(), "part\t7\t2D\tduration=500;size=40", 2);

            Assert.That(asset.Kind, Is.EqualTo(EffectKind.Part));
            Assert.That(asset.Path, Is.EqualTo("texture/effect/_imported/7/2.part"));
            Assert.That(asset.Row.Space, Is.EqualTo(EffectRowSpace.TwoD));
            Assert.That(asset.Row.Duration.Min, Is.EqualTo(500f));
            Assert.That(asset.Row.SourceLine, Is.EqualTo(12));
            Assert.That(asset.Row.SourceRevision, Is.EqualTo(Revision));
            Assert.That(asset.TextureNames, Is.Empty);
            Assert.That(asset.Textures, Is.Empty);
        }

        [TestCase("ring\t7\tduration=500", EffectKind.Ring, "texture/effect/_imported/7/0.ring")]
        [TestCase("spr\t7\tparticle1\t1\t-", EffectKind.Spr, "texture/effect/_imported/7/0.spr")]
        [TestCase("func\t7\tquake\t100\t400", EffectKind.Shake, "texture/effect/_imported/7/0.shake")]
        public void EachRowKind_HasItsEffectKindAndKey(string line, EffectKind kind, string key)
        {
            var asset = Build(Context(), line);

            Assert.That(asset.Kind, Is.EqualTo(kind));
            Assert.That(asset.Path, Is.EqualTo(key));
        }

        [Test]
        public void TheTextures_KeepTheirFullSourcePath_AndAreConverted()
        {
            PutTexture("texture/effect/a.bmp", "a.bmp");
            PutTexture("texture/other/b.bmp", "KEY8.BMP");
            var ctx = Context();

            var asset = Build(ctx, "part\t7\t3D\tfileList=effect\\a.bmp,other\\b.bmp");

            Assert.That(asset.TextureNames, Is.EqualTo(new[] { "texture/effect/a.bmp", "texture/other/b.bmp" }));
            Assert.That(asset.Textures.Length, Is.EqualTo(2));
            Assert.That(asset.Textures[0], Is.SameAs(ctx.EffectTexture(RoPath.Parse("texture/effect/a.bmp")).Value));
            Assert.That(asset.Textures[1], Is.SameAs(ctx.EffectTexture(RoPath.Parse("texture/other/b.bmp")).Value));
            Assert.That(asset.Textures[0], Is.Not.SameAs(asset.Textures[1]));
            Assert.That(ctx.Report.Issues, Is.Empty);
        }

        [Test]
        public void AMissingTexture_IsThePlaceholderAndOneTextureMissing()
        {
            var ctx = Context();
            var report = new RoReport();

            var asset = RoEffectRowAssets.Build(ctx, Row("ring\t7\ttextureName=ring_blue"), Revision, report);

            Assert.That(asset.TextureNames, Is.EqualTo(new[] { "texture/effect/ring_blue.tga" }));
            Assert.That(asset.Textures[0], Is.Not.Null);
            Assert.That(asset.Textures[0], Is.SameAs(RoPlaceholders.MissingTexture(ctx).Value));
            Assert.That(report.Issues.Count(i => i.Code == RoIssueCode.TextureMissing), Is.EqualTo(1), "o relatório passado");
            Assert.That(ctx.Report.Issues.Count(i => i.Code == RoIssueCode.TextureMissing), Is.EqualTo(1));
        }

        [Test]
        public void AQuake_HoldsItsTimesAndLength()
        {
            var asset = Build(Context(), "func\t92\tquake\t1200\t650");

            Assert.That(asset.Shake.DelayMs, Is.EqualTo(1200f));
            Assert.That(asset.Shake.DurationMs, Is.EqualTo(650f));
            Assert.That(asset.Length, Is.EqualTo(1.85f).Within(1e-6f));
            Assert.That(asset.TextureNames, Is.Empty);
        }

        [Test]
        public void Doubtful_NamesTheRevision_AndKeepsTheParserEntries()
        {
            var part = Build(Context(), "part\t7\t3D\tdelay=100");
            var quake = Build(Context(), "func\t7\tquake\t0\t100");

            Assert.That(part.Doubtful, Has.Member("valor: rustnarok 5f860af, a verificar"));
            Assert.That(part.Doubtful.Any(d => d.StartsWith("delay:", StringComparison.Ordinal)), Is.True);
            Assert.That(quake.Doubtful, Is.EqualTo(new[] { "valor: rustnarok 5f860af, a verificar" }));
        }

        [Test]
        public void Build_DoesNotWriteTheEffectAsset()
        {
            PutTexture("texture/effect/a.bmp", "a.bmp");

            var asset = Build(Context(), "part\t7\t3D\tfile=effect\\a.bmp");

            Assert.That(AssetDatabase.Contains(asset), Is.False);
            Assert.That(AssetDatabase.FindAssets("t:EffectAsset", new[] { RoImportTestRoot.Folder }), Is.Empty);
            string output = RoEffectOutputPaths.Asset(_roots, RoPath.Parse(asset.Path));
            Assert.That(File.Exists(RoImportTestRoot.FullPath(output)), Is.False);
            Assert.That(Directory.GetFiles(_ledger), Is.Empty, "o ledger é de quem chama");
        }
    }
}
