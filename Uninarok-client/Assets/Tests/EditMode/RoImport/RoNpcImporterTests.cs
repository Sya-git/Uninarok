using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.RoImport.Editor.Ui;
using Uninarok.RoImport.Tests.Catalog;
using Uninarok.World.UI;

namespace Uninarok.RoImport.Tests
{
    // SPEC-0028 FR-4, FR-7; PLAN-0028 4.7 e 6. Lê os arquivos reais do GRF (ignorado sem eles) e grava só na pasta
    // descartável, com um Addressables próprio: os assets e o Addressables do projeto não são tocados.
    [Category(CatalogTestFiles.Category)]
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public class RoNpcImporterTests
    {
        const string AssetPath = RoImportTestRoot.Folder + "/NpcSkin.asset";
        const string Ui = RoNpcSkinImporter.UiFolder;
        const string Illustration = "kafra_01";

        // Peça (campo do NpcSkin) e arquivo de origem, pela tabela do plano.
        static readonly (string Field, string File)[] Table =
        {
            ("NextNormal", Ui + "btn_next"), ("NextOver", Ui + "btn_next_a"), ("NextPressed", Ui + "btn_next_b"),
            ("CloseNormal", Ui + "btn_close"), ("CloseOver", Ui + "btn_close_a"), ("ClosePressed", Ui + "btn_close_b"),
            ("OkNormal", Ui + "btn_ok"), ("OkOver", Ui + "btn_ok_a"), ("OkPressed", Ui + "btn_ok_b"),
            ("CancelNormal", Ui + "btn_cancel"), ("CancelOver", Ui + "btn_cancel_a"), ("CancelPressed", Ui + "btn_cancel_b"),
        };

        RoImportOptions _options;
        string _ledger;

        [SetUp]
        public void SetUp()
        {
            var source = new RoFolderSource(CatalogTestFiles.DataRoot);   // ignora o teste sem o GRF
            _ledger = Path.Combine(Path.GetTempPath(), "RoImportTests", Guid.NewGuid().ToString("N"));
            _options = new RoImportOptions
            {
                Source = source,
                Roots = RoImportTestRoot.Create(),
                LedgerFolder = _ledger,
            };
        }

        [TearDown]
        public void TearDown()
        {
            RoImportTestRoot.Delete();
            if (Directory.Exists(_ledger)) Directory.Delete(_ledger, recursive: true);
        }

        string Output(RoPath path) => RoOutputPaths.Texture(_options.Roots, path);

        [Test]
        public void EverySkinPiece_IsReadFromTheGrf_AndGetsTheSpriteOfItsSource()
        {
            var fields = typeof(NpcSkin).GetFields(BindingFlags.Public | BindingFlags.Instance)
                .Where(f => f.FieldType == typeof(Sprite)).Select(f => f.Name);
            CollectionAssert.AreEquivalent(fields, Table.Select(p => p.Field));
            CollectionAssert.AreEquivalent(Table.Select(p => p.File), RoNpcSkinImporter.SourceFiles());

            RoNpcSkinImporter.Run(_options, AssetPath);

            var skin = AssetDatabase.LoadAssetAtPath<NpcSkin>(AssetPath);
            Assert.IsNotNull(skin);
            Assert.IsFalse(EditorUtility.IsDirty(skin));
            foreach (var (field, file) in Table)
            {
                var sprite = (Sprite)typeof(NpcSkin).GetField(field).GetValue(skin);
                Assert.AreEqual(Output(RoPath.Parse(file + ".bmp")), AssetDatabase.GetAssetPath(sprite), field);
            }
        }

        [Test]
        public void TheKafraIllustration_IsReadFromTheGrf_AndRegisteredByItsName()
        {
            var expected = RoPath.Parse(RoNpcIllustrationImporter.IllustrationFolder + Illustration + ".bmp");
            var all = RoNpcIllustrationImporter.SourceFiles(_options.Source);
            CollectionAssert.Contains(all, expected);

            // Só esta imagem: a pasta inteira tem centenas e não cabe num teste.
            _options.Source = new SingleFileSource(_options.Source, expected);
            var settings = AddressableAssetSettings.Create(RoImportTestRoot.Folder + "/aa", "TestAddressables", false, true);
            _options.CatalogAddressables = settings;

            Assert.AreEqual(1, RoNpcIllustrationImporter.Run(_options));

            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>(Output(expected)), "o cache carrega um Sprite");
            string guid = AssetDatabase.AssetPathToGUID(Output(expected));
            var entry = settings.FindGroup(RoNpcIllustrationImporter.Group).entries.Single();
            Assert.AreEqual(guid, entry.guid);
            Assert.AreEqual("npc-illust/" + Illustration, entry.address);
            Assert.IsNull(AddressableAssetSettingsDefaultObject.Settings.FindAssetEntry(guid), "a saída do teste não é do jogo");
        }

        // A fonte real restrita a um arquivo: a leitura continua sendo a do GRF, só a listagem é menor.
        sealed class SingleFileSource : IRoSource
        {
            readonly IRoSource _inner;
            readonly RoPath _only;

            public SingleFileSource(IRoSource inner, RoPath only)
            {
                _inner = inner;
                _only = only;
            }

            public bool TryGetFile(RoPath path, out RoSourceFile file) => _inner.TryGetFile(path, out file);

            public IEnumerable<RoPath> Enumerate(string folderPrefix) =>
                _inner.Enumerate(folderPrefix).Where(path => path.Equals(_only));
        }
    }
}
