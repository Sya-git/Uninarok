using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.RoImport.Editor.Ui;
using Uninarok.UI;

namespace Uninarok.RoImport.Tests
{
    // SPEC-0018 FR-4; PLAN-0018 4.5 e 6. Imagens sintéticas (cópias das fixtures): não precisa dos dados do cliente.
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public class RoUiSkinImporterTests
    {
        const string AssetPath = RoImportTestRoot.Folder + "/UiSkin.asset";

        // Peça (campo do UiSkin) e arquivo de origem, pela tabela do plano.
        static readonly (string Field, string File)[] Table =
        {
            ("TitleLeft", "skill_upbar_left"), ("TitleMid", "skill_upbar_mid"), ("TitleRight", "skill_upbar_right"),
            ("FooterLeft", "skill_botbar_left"), ("FooterMid", "skill_botbar_mid"), ("FooterRight", "skill_botbar_right"),
            ("TitleIconNormal", "sys_base_off"), ("TitleIconHover", "sys_base_on"),
            ("CloseNormal", "sys_close_off"), ("CloseHover", "sys_close_on"),
            ("MinimizeNormal", "sys_mini_off"), ("MinimizeHover", "sys_mini_on"),
            ("Slot", "itemwin_mid"),
            ("ButtonNormal", "btn_close"), ("ButtonHover", "btn_close_a"), ("ButtonPressed", "btn_close_b"),
        };

        RoImportOptions _options;
        string _temp;

        [SetUp]
        public void SetUp()
        {
            var roots = RoImportTestRoot.Create();
            _temp = Path.Combine(Path.GetTempPath(), "RoImportTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Piece(string.Empty));
            string image = Path.Combine(RoFolderSourceTests.FixtureRoot, "texture", "유저인터페이스", "button.bmp");
            foreach (var (_, file) in Table) File.Copy(image, Piece(file + ".bmp"));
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

        string Piece(string fileName) => Path.Combine(_temp, RoUiSkinImporter.SourceFolder, fileName);

        string Output(string file) => RoOutputPaths.Texture(_options.Roots, RoPath.Parse(RoUiSkinImporter.SourceFolder + file + ".bmp"));

        static Sprite Value(UiSkin skin, string field) => (Sprite)typeof(UiSkin).GetField(field).GetValue(skin);

        [Test]
        public void Table_CoversEverySpritePieceOfTheSkin()
        {
            var fields = typeof(UiSkin).GetFields(BindingFlags.Public | BindingFlags.Instance)
                .Where(f => f.FieldType == typeof(Sprite)).Select(f => f.Name);

            CollectionAssert.AreEquivalent(fields, Table.Select(p => p.Field));
        }

        [Test]
        public void EveryPiece_GetsTheSpriteOfItsSource_AndTheAssetIsSaved()
        {
            RoUiSkinImporter.Run(_options, AssetPath);

            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>(AssetPath);
            Assert.IsNotNull(skin);
            Assert.IsFalse(EditorUtility.IsDirty(skin));
            foreach (var (field, file) in Table)
                Assert.AreEqual(Output(file), AssetDatabase.GetAssetPath(Value(skin, field)), field);
        }

        [Test]
        public void MissingOrCorruptSource_LeavesThePieceNull()
        {
            File.Delete(Piece("sys_mini_on.bmp"));
            File.Copy(Path.Combine(RoFolderSourceTests.FixtureRoot, "texture", "corrupt.bmp"), Piece("itemwin_mid.bmp"), true);

            var skin = RoUiSkinImporter.Run(_options, AssetPath);

            // Assert.IsTrue com ==: um Sprite destruído ou ausente conta como nulo para a Unity.
            Assert.IsTrue(skin.MinimizeHover == null, "ausente");
            Assert.IsTrue(skin.Slot == null, "corrompida");
            Assert.IsTrue(skin.MinimizeNormal != null);
        }

        [Test]
        public void RunningAgain_UpdatesTheSameAsset_AndClearsAPieceThatVanished()
        {
            var first = RoUiSkinImporter.Run(_options, AssetPath);
            string guid = AssetDatabase.AssetPathToGUID(AssetPath);
            File.Delete(Piece("btn_close.bmp"));

            var second = RoUiSkinImporter.Run(_options, AssetPath);

            Assert.AreSame(first, second);
            Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(AssetPath));
            Assert.IsTrue(second.ButtonNormal == null);
            Assert.IsTrue(second.ButtonHover != null);
        }
    }
}
