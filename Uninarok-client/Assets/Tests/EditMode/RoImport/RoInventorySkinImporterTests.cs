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
    // SPEC-0026 FR-1, FR-9, FR-12, FR-17; PLAN-0026 4.9 e 6. Imagens sintéticas (cópias das fixtures): não precisa dos
    // dados do cliente.
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public class RoInventorySkinImporterTests
    {
        const string AssetPath = RoImportTestRoot.Folder + "/InventorySkin.asset";
        const string Basic = RoInventorySkinImporter.BasicFolder;
        const string Inventory = RoInventorySkinImporter.InventoryFolder;
        const string Root = RoInventorySkinImporter.UiFolder;

        // Peça (campo do InventorySkin) e arquivo de origem.
        static readonly (string Field, string File)[] Table =
        {
            ("TabItem", Basic + "tab_pri_01"), ("TabEquip", Basic + "tab_pri_02"),
            ("TabEtc", Basic + "tab_pri_03"), ("TabFav", Basic + "tab_pri_04"),
            ("Slot", Basic + "itemwin_mid"), ("NewItem", Basic + "new_item"),
            ("DropLockOn", Inventory + "item_drop_lock_on"), ("DropLockOff", Inventory + "item_drop_lock_off"),
            ("WeightIcon", Inventory + "icon_weight"), ("CountIcon", Inventory + "icon_num"),
            ("ResizeHandle", Basic + "btn_comparison_resize"),
            ("EmptyCardSlot", Root + "empty_card_slot"), ("DisabledCardSlot", Root + "disable_card_slot"),
        };

        RoImportOptions _options;
        string _temp;

        [SetUp]
        public void SetUp()
        {
            var roots = RoImportTestRoot.Create();
            _temp = Path.Combine(Path.GetTempPath(), "RoImportTests", Guid.NewGuid().ToString("N"));
            string image = Path.Combine(RoFolderSourceTests.FixtureRoot, "texture", "유저인터페이스", "button.bmp");
            foreach (var (_, file) in Table)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Piece(file)));
                File.Copy(image, Piece(file));
            }
            _options = new RoImportOptions
            {
                Source = new RoFolderSource(_temp),
                Roots = roots,
                LedgerFolder = Path.Combine(_temp, "ledger"),
            };
        }

        [TearDown]
        public void TearDown()
        {
            RoImportTestRoot.Delete();
            if (Directory.Exists(_temp)) Directory.Delete(_temp, recursive: true);
        }

        string Piece(string file) => Path.Combine(_temp, file + ".bmp");

        string Output(string file) => RoOutputPaths.Texture(_options.Roots, RoPath.Parse(file + ".bmp"));

        static Sprite Value(InventorySkin skin, string field) => (Sprite)typeof(InventorySkin).GetField(field).GetValue(skin);

        [Test]
        public void Table_CoversEverySpritePieceOfTheSkin()
        {
            var fields = typeof(InventorySkin).GetFields(BindingFlags.Public | BindingFlags.Instance)
                .Where(f => f.FieldType == typeof(Sprite)).Select(f => f.Name);

            CollectionAssert.AreEquivalent(fields, Table.Select(p => p.Field));
            CollectionAssert.AreEquivalent(Table.Select(p => p.File), RoInventorySkinImporter.SourceFiles());
        }

        [Test]
        public void EveryPiece_GetsTheSpriteOfItsSource_NeverThePlaceholder_AndTheAssetIsSaved()
        {
            RoInventorySkinImporter.Run(_options, AssetPath);

            var skin = AssetDatabase.LoadAssetAtPath<InventorySkin>(AssetPath);
            Assert.IsNotNull(skin);
            Assert.IsFalse(EditorUtility.IsDirty(skin));
            foreach (var (field, file) in Table)
            {
                string path = AssetDatabase.GetAssetPath(Value(skin, field));
                Assert.AreEqual(Output(file), path, field);
                StringAssert.DoesNotContain("_placeholders", path, "textura magenta");
            }
        }

        [Test]
        public void MissingOrCorruptSource_LeavesThePieceNull_WithOneWarningEach()
        {
            File.Delete(Piece(Basic + "new_item"));
            File.Copy(Path.Combine(RoFolderSourceTests.FixtureRoot, "texture", "corrupt.bmp"),
                Piece(Inventory + "icon_weight"), true);
            LogAssert.Expect(LogType.Warning, new Regex(@"\[InventorySkin\].*new_item"));
            LogAssert.Expect(LogType.Warning, new Regex(@"\[InventorySkin\].*icon_weight"));

            var skin = RoInventorySkinImporter.Run(_options, AssetPath);

            // Assert.IsTrue com ==: um Sprite destruído ou ausente conta como nulo para a Unity.
            Assert.IsTrue(skin.NewItem == null, "ausente");
            Assert.IsTrue(skin.WeightIcon == null, "corrompida");
            Assert.IsTrue(skin.Slot != null);
            Assert.IsTrue(skin.CountIcon != null);
        }

        [Test]
        public void RunningAgain_UpdatesTheSameAsset_AndClearsAPieceThatVanished()
        {
            var first = RoInventorySkinImporter.Run(_options, AssetPath);
            string guid = AssetDatabase.AssetPathToGUID(AssetPath);
            File.Delete(Piece(Basic + "tab_pri_04"));
            LogAssert.Expect(LogType.Warning, new Regex(@"\[InventorySkin\].*tab_pri_04"));

            var second = RoInventorySkinImporter.Run(_options, AssetPath);

            Assert.AreSame(first, second);
            Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(AssetPath));
            Assert.IsTrue(second.TabFav == null);
            Assert.IsTrue(second.TabItem != null);
        }
    }
}
