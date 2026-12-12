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
    // SPEC-0020 FR-3, FR-8, FR-9; PLAN-0020 4.6 e 6. Imagens sintéticas (cópias das fixtures): não precisa dos dados do cliente.
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public class RoHotbarSkinImporterTests
    {
        const string AssetPath = RoImportTestRoot.Folder + "/HotbarSkin.asset";
        const string Shortcut = RoHotbarSkinImporter.ShortcutFolder;
        const string Basic = RoHotbarSkinImporter.BasicFolder;
        const string Root = RoHotbarSkinImporter.UiFolder;

        // Peça (campo do HotbarSkin) e arquivo de origem, pela tabela do plano.
        static readonly (string Field, string File)[] Table =
        {
            ("BarFrame", Shortcut + "shortcut_frame_item_2"), ("LastBarFrame", Shortcut + "shortcut_frame_item"),
            ("ExtraFrame", Basic + "quickslot"),
            ("TabOne", Root + "shortcut_1_bts"), ("TabTwo", Root + "shortcut_2_bts"),
            ("FewerNormal", Shortcut + "btn_minus_normal"), ("FewerOver", Shortcut + "btn_minus_over"),
            ("FewerPressed", Shortcut + "btn_minus_press"),
            ("MoreNormal", Shortcut + "btn_plus_normal"), ("MoreOver", Shortcut + "btn_plus_over"),
            ("MorePressed", Shortcut + "btn_plus_press"), ("MoreDisabled", Shortcut + "btn_plus_disable"),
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

        static Sprite Value(HotbarSkin skin, string field) => (Sprite)typeof(HotbarSkin).GetField(field).GetValue(skin);

        [Test]
        public void Table_CoversEverySpritePieceOfTheSkin()
        {
            var fields = typeof(HotbarSkin).GetFields(BindingFlags.Public | BindingFlags.Instance)
                .Where(f => f.FieldType == typeof(Sprite)).Select(f => f.Name);

            CollectionAssert.AreEquivalent(fields, Table.Select(p => p.Field));
            CollectionAssert.AreEquivalent(Table.Select(p => p.File), RoHotbarSkinImporter.SourceFiles());
        }

        [Test]
        public void EveryPiece_GetsTheSpriteOfItsSource_NeverThePlaceholder_AndTheAssetIsSaved()
        {
            RoHotbarSkinImporter.Run(_options, AssetPath);

            var skin = AssetDatabase.LoadAssetAtPath<HotbarSkin>(AssetPath);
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
            File.Delete(Piece(Basic + "quickslot"));
            File.Copy(Path.Combine(RoFolderSourceTests.FixtureRoot, "texture", "corrupt.bmp"), Piece(Shortcut + "btn_plus_over"), true);
            LogAssert.Expect(LogType.Warning, new Regex(@"\[HotbarSkin\].*quickslot"));
            LogAssert.Expect(LogType.Warning, new Regex(@"\[HotbarSkin\].*btn_plus_over"));

            var skin = RoHotbarSkinImporter.Run(_options, AssetPath);

            // Assert.IsTrue com ==: um Sprite destruído ou ausente conta como nulo para a Unity.
            Assert.IsTrue(skin.ExtraFrame == null, "ausente");
            Assert.IsTrue(skin.MoreOver == null, "corrompida");
            Assert.IsTrue(skin.BarFrame != null);
            Assert.IsTrue(skin.MoreNormal != null);
        }

        [Test]
        public void RunningAgain_UpdatesTheSameAsset_AndClearsAPieceThatVanished()
        {
            var first = RoHotbarSkinImporter.Run(_options, AssetPath);
            string guid = AssetDatabase.AssetPathToGUID(AssetPath);
            File.Delete(Piece(Root + "shortcut_2_bts"));
            LogAssert.Expect(LogType.Warning, new Regex(@"\[HotbarSkin\].*shortcut_2_bts"));

            var second = RoHotbarSkinImporter.Run(_options, AssetPath);

            Assert.AreSame(first, second);
            Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(AssetPath));
            Assert.IsTrue(second.TabTwo == null);
            Assert.IsTrue(second.TabOne != null);
        }
    }
}
