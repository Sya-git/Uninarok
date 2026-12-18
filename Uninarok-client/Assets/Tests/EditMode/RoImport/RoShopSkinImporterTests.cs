using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.RoImport.Editor.Ui;
using Uninarok.World.UI;

namespace Uninarok.RoImport.Tests
{
    // SPEC-0029 FR-2; PLAN-0029 4.9 e 6. A origem é uma pasta temporária com cópias da imagem sintética do repositório
    // (Fixtures~/data/texture/a.bmp) nos caminhos das peças: nenhum dado do cliente é lido. A saída vai para a pasta
    // descartável, nunca para Data/UI/ShopSkin.asset.
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public class RoShopSkinImporterTests
    {
        const string AssetPath = RoImportTestRoot.Folder + "/ShopSkin.asset";

        RoImportOptions _options;
        string _temp;

        [SetUp]
        public void SetUp()
        {
            _temp = Path.Combine(Path.GetTempPath(), "RoImportTests", Guid.NewGuid().ToString("N"));
            _options = new RoImportOptions
            {
                Roots = RoImportTestRoot.Create(),
                LedgerFolder = Path.Combine(_temp, "ledger"),
            };
        }

        [TearDown]
        public void TearDown()
        {
            RoImportTestRoot.Delete();
            if (Directory.Exists(_temp)) Directory.Delete(_temp, recursive: true);
        }

        // Copia a imagem sintética para cada caminho (sem extensão) pedido e aponta a origem para a pasta.
        void Provide(string[] files)
        {
            string root = Path.Combine(_temp, "data");
            Directory.CreateDirectory(root);
            byte[] bmp = File.ReadAllBytes(Path.Combine(RoFolderSourceTests.FixtureRoot, "texture", "a.bmp"));
            foreach (string file in files)
            {
                string disk = Path.Combine(root, (file + ".bmp").Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(disk));
                File.WriteAllBytes(disk, bmp);
            }

            _options.Source = new RoFolderSource(root);
        }

        static Sprite Piece(ShopSkin skin, string field) => (Sprite)typeof(ShopSkin).GetField(field).GetValue(skin);

        [Test]
        public void EverySkinPiece_HasAnImporterSource()
        {
            var fields = typeof(ShopSkin).GetFields(BindingFlags.Public | BindingFlags.Instance)
                .Where(f => f.FieldType == typeof(Sprite)).Select(f => f.Name);

            Assert.AreEqual(fields.Count(), RoShopSkinImporter.SourceFiles().Length);
            CollectionAssert.AreEquivalent(new[]
            {
                "BuyNormal", "BuyOver", "BuyPressed", "SellNormal", "SellOver", "SellPressed",
                "OkNormal", "OkOver", "OkPressed", "CancelNormal", "CancelOver", "CancelPressed", "ResizeHandle",
            }, fields);
        }

        [Test]
        public void AllPiecesPresent_FillsEverySpriteFromItsSource_AndSavesTheAsset()
        {
            string[] files = RoShopSkinImporter.SourceFiles();
            Provide(files);

            var skin = RoShopSkinImporter.Run(_options, AssetPath);

            Assert.IsNotNull(skin);
            Assert.IsFalse(EditorUtility.IsDirty(skin));
            string[] fields =
            {
                "BuyNormal", "BuyOver", "BuyPressed", "SellNormal", "SellOver", "SellPressed",
                "OkNormal", "OkOver", "OkPressed", "CancelNormal", "CancelOver", "CancelPressed", "ResizeHandle",
            };
            for (int i = 0; i < fields.Length; i++)
            {
                Sprite sprite = Piece(skin, fields[i]);
                Assert.IsTrue(sprite != null, fields[i]);
                Assert.AreEqual(RoOutputPaths.Texture(_options.Roots, RoPath.Parse(files[i] + ".bmp")),
                    AssetDatabase.GetAssetPath(sprite), fields[i]);
            }
        }

        [Test]
        public void MissingPiece_LeavesItNull_WithOneWarning_AndTheOthersAreFilled()
        {
            string[] files = RoShopSkinImporter.SourceFiles();
            string missing = RoShopSkinImporter.UiFolder + "btn_sell_a";
            Provide(files.Where(f => f != missing).ToArray());
            LogAssert.Expect(LogType.Warning, new Regex(@"\[ShopSkin\].*btn_sell_a"));

            var skin = RoShopSkinImporter.Run(_options, AssetPath);

            Assert.IsTrue(skin.SellOver == null, "peça ausente fica nula");
            Assert.IsTrue(skin.SellNormal != null);
            Assert.IsTrue(skin.SellPressed != null);
            Assert.IsTrue(skin.ResizeHandle != null);
        }

        [Test]
        public void NoPiecesAtAll_LeavesEverySpriteNull_WithoutError()
        {
            Provide(new string[0]);
            string[] files = RoShopSkinImporter.SourceFiles();
            foreach (string file in files)
                LogAssert.Expect(LogType.Warning, new Regex(@"\[ShopSkin\].*" + Regex.Escape(file.Substring(file.LastIndexOf('/') + 1))));

            var skin = RoShopSkinImporter.Run(_options, AssetPath);

            foreach (var field in typeof(ShopSkin).GetFields(BindingFlags.Public | BindingFlags.Instance))
                Assert.IsTrue(((Sprite)field.GetValue(skin)) == null, field.Name);
        }
    }
}
