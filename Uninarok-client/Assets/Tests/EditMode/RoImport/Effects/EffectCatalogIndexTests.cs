using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;
using Uninarok.Effects;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Effects;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.RoImport.Editor.Writing;
using RoImportApi = Uninarok.RoImport.Editor.Pipeline.RoImport;

namespace Uninarok.RoImport.Tests.Effects
{
    // TASKS-0012 T4.5 (FR-5, FR-10; PLAN-0012 4.4): the effect catalog index. Assets are made directly under temporary output
    // roots; the data folder holds placeholder files, because only their presence is asked.
    public class EffectCatalogIndexTests
    {
        const string A = "sprite/이팩트/a.act";
        const string B = "sprite/이팩트/b.act";
        const string Gone = "sprite/이팩트/gone.act";
        const string Quad = "texture/effect/_authored/glow.quad";

        string _data, _ledger;
        RoOutputRoots _roots;
        RoAssetWriter _writer;
        AddressableAssetSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _roots = RoImportTestRoot.Create();
            _writer = new RoAssetWriter(_roots);
            _settings = AddressableAssetSettings.Create(RoImportTestRoot.Folder + "/aa", "TestAddressables", false, true);
            string temp = Path.Combine(Path.GetTempPath(), "EffectCatalogIndexTests", System.Guid.NewGuid().ToString("N"));
            _data = Path.Combine(temp, "data");
            _ledger = Path.Combine(temp, "ledger");
            Directory.CreateDirectory(_ledger);
            Put(A); Put(B);
        }

        [TearDown]
        public void TearDown()
        {
            RoImportTestRoot.Delete();
            string temp = Path.GetDirectoryName(_data);
            if (Directory.Exists(temp)) Directory.Delete(temp, true);
        }

        void Put(string relative)
        {
            string full = Path.Combine(_data, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllText(full, "placeholder");
        }

        string Generated(string name) => RoEffectOutputPaths.Root(_roots) + "/" + name + ".asset";
        string Authored(string key) => RoEffectOutputPaths.AuthoredRoot(_roots) + "/" + key + ".asset";

        string Make(string assetPath, string key, EffectKind kind = EffectKind.Sprite)
        {
            var e = ScriptableObject.CreateInstance<EffectAsset>();
            e.Path = key; e.Kind = kind;
            _writer.UpsertObject(assetPath, e);
            return AssetDatabase.AssetPathToGUID(assetPath);
        }

        RoReport Run() => RoImportApi.EffectIndex(new RoImportOptions
        {
            Source = new RoFolderSource(_data), Roots = _roots, LedgerFolder = _ledger, ShowProgress = false, CatalogAddressables = _settings,
        });

        EffectCatalogIndex Index() => AssetDatabase.LoadAssetAtPath<EffectCatalogIndex>(RoEffectOutputPaths.Index(_roots));

        [Test]
        public void OneEntryPerAsset_SortedByKey_WithGuidReferences()
        {
            string gb = Make(Generated("sprite/이팩트/b.act"), B);
            string ga = Make(Generated("sprite/이팩트/a.act"), A);
            string gq = Make(Authored(Quad), Quad, EffectKind.Quad);

            var report = Run();

            Assert.That(report.Failed, Is.EqualTo(0), report.Summarize());
            var index = Index();
            Assert.That(index, Is.Not.Null);
            Assert.That(index.Keys, Is.EqualTo(new[] { A, B, Quad }));
            Assert.That(index.Assets.Select(r => r.Guid), Is.EqualTo(new[] { ga, gb, gq }));
            Assert.That(index.Assets.Length, Is.EqualTo(index.Keys.Length));
            Assert.That(index.SourceMissing, Is.EqualTo(new[] { false, false, false }), "authored assets have no source");
            Assert.That(report.Issues.Count, Is.EqualTo(0));
        }

        [Test]
        public void DuplicateKey_IsOneWarning_AndTheOrdinalFirstPathWins()
        {
            string first = Make(Generated("sprite/이팩트/a.act"), A);
            Make(Generated("sprite/이팩트/z_copy.act"), A);

            var report = Run();

            Assert.That(report.Issues.Count(i => i.Code == RoIssueCode.EffectKeyDuplicate), Is.EqualTo(1), report.Summarize());
            var index = Index();
            Assert.That(index.Keys, Is.EqualTo(new[] { A }));
            Assert.That(index.Assets[0].Guid, Is.EqualTo(first));
        }

        [Test]
        public void TheIndex_HoldsKeysAndReferencesOnly()
        {
            Make(Generated("sprite/이팩트/a.act"), A);
            Run();

            var fields = typeof(EffectCatalogIndex).GetFields().Select(f => f.Name).OrderBy(n => n).ToArray();
            Assert.That(fields, Is.EqualTo(new[] { "Assets", "Keys", "SourceMissing", "UsesHits" }));
            Assert.That(typeof(EffectAssetRef).GetFields().Select(f => f.Name), Is.EqualTo(new[] { "Guid" }));
        }

        [Test]
        public void SourceMissing_IsSetWhenTheSourceFileIsGone()
        {
            Make(Generated("sprite/이팩트/a.act"), A);
            Make(Generated("sprite/이팩트/gone.act"), Gone);

            Run();

            var index = Index();
            Assert.That(index.Keys, Is.EqualTo(new[] { A, Gone }));
            Assert.That(index.SourceMissing, Is.EqualTo(new[] { false, true }));
        }

        // SPEC-0014 FR-11: um asset de linha importada não tem arquivo no client, então não é SourceMissing.
        [Test]
        public void SourceMissing_IsNotSetForImportedRowKeys()
        {
            const string imported = "texture/effect/_imported/15/0.part";
            Make(Generated(imported), imported, EffectKind.Part);
            Make(Generated("sprite/이팩트/gone.act"), Gone);

            Run();

            var index = Index();
            Assert.That(index.Keys, Is.EqualTo(new[] { Gone, imported }));
            Assert.That(index.SourceMissing, Is.EqualTo(new[] { true, false }));
        }

        [Test]
        public void UnchangedIndex_IsNotRewritten_AndTheLedgerIsSkipped()
        {
            Make(Generated("sprite/이팩트/a.act"), A);
            Make(Authored(Quad), Quad, EffectKind.Quad);
            var first = Run();
            Assert.That(first.Created, Is.EqualTo(1), first.Summarize());
            string path = RoEffectOutputPaths.Index(_roots);
            string guid = AssetDatabase.AssetPathToGUID(path);
            var stamp = File.GetLastWriteTimeUtc(RoImportTestRoot.FullPath(path));

            var again = Run();

            Assert.That(again.Skipped, Is.EqualTo(1), again.Summarize());
            Assert.That(again.Created + again.Updated, Is.EqualTo(0));
            Assert.That(AssetDatabase.AssetPathToGUID(path), Is.EqualTo(guid));
            Assert.That(File.GetLastWriteTimeUtc(RoImportTestRoot.FullPath(path)), Is.EqualTo(stamp));

            Make(Generated("sprite/이팩트/b.act"), B);
            var changed = Run();
            Assert.That(changed.Updated, Is.EqualTo(1), changed.Summarize());
            Assert.That(AssetDatabase.AssetPathToGUID(path), Is.EqualTo(guid), "rewritten in place");
        }

        [Test]
        public void AnAuthoredAsset_ThatIsNotWhereItsPathSays_IsAMismatchWarning()
        {
            Make(Authored("texture/effect/_authored/elsewhere.quad"), Quad, EffectKind.Quad);

            var report = Run();

            var issue = report.Issues.Single(i => i.Code == RoIssueCode.EffectKeyPathMismatch);
            Assert.That(issue.Item, Is.EqualTo(Authored("texture/effect/_authored/elsewhere.quad")));
            Assert.That(Index().Keys, Is.EqualTo(new[] { Quad }), "still listed under its own key");
        }

        // FR-13 (D47): o índice diz, sem carregar o asset, quem tem um objeto por golpe.
        [Test]
        public void UsesHits_IsDerivedFromTheAsset_AndASecondRunChangesNothing()
        {
            const string fireBolt = "texture/effect/_authored/fire_bolt/fire_bolt.proc";
            const string fireBall = "texture/effect/_authored/fire_ball/fire_ball.proc";
            const string stone = "texture/effect/_authored/projectile/308.proc";
            const string perHit = "texture/effect/_imported/15/0.part";
            const string fixedCopies = "texture/effect/_imported/15/1.part";
            const string str = "texture/effect/firewall.str";
            Put(str);
            MakeProcedural(fireBolt, "fall_per_hit");
            // Revisão 2026-12-10 (D59): "usa golpes" é por asset; o 24 dá o golpe na chegada, o 308 não.
            MakeProcedural(fireBall, "projectile", new ProjectileParams { HitOnArrival = true });
            MakeProcedural(stone, "projectile", new ProjectileParams { HitOnArrival = false });
            MakeRow(perHit, -1);
            MakeRow(fixedCopies, 3);
            Make(Generated(str), str, EffectKind.Str);

            var report = Run();

            Assert.That(report.Failed, Is.EqualTo(0), report.Summarize());
            var index = Index();
            Assert.That(index.Keys, Is.EqualTo(new[] { fireBall, fireBolt, stone, perHit, fixedCopies, str }));
            Assert.That(index.UsesHits, Is.EqualTo(new[] { true, true, false, true, false, false }));
            Assert.That(RoEffectCatalogIndexConverter.RulesVersion, Is.EqualTo(3), "o UsesHits por asset muda o que o índice guarda");

            var again = Run();
            Assert.That(again.Skipped, Is.EqualTo(1), again.Summarize());
            Assert.That(again.Created + again.Updated, Is.EqualTo(0));
        }

        void MakeProcedural(string key, string procedure, EffectProcedureParams parameters = null)
        {
            var e = ScriptableObject.CreateInstance<EffectAsset>();
            e.Path = key; e.Kind = EffectKind.Procedural;
            e.Authored = new AuthoredData { Procedure = procedure, Params = parameters };
            _writer.UpsertObject(Authored(key), e);
        }

        void MakeRow(string key, int duplicate)
        {
            var e = ScriptableObject.CreateInstance<EffectAsset>();
            e.Path = key; e.Kind = EffectKind.Part;
            e.Row = new EffectRowData { Duplicate = duplicate };
            _writer.UpsertObject(Authored(key), e);
        }

        [Test]
        public void TheKind_AndMenuJobArePartOfTheRegistry()
        {
            Assert.That(RoConverterRegistry.For(RoJobKind.EffectIndex), Is.TypeOf<RoEffectCatalogIndexConverter>());
            Assert.That(RoEffectCatalogIndexConverter.JobPath.Canonical, Is.EqualTo("effect/_index"));
        }
    }
}
