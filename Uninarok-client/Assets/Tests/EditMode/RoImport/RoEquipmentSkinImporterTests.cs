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
    // SPEC-0027 FR-1, FR-3; PLAN-0027 4.8 e 6. Os casos sintéticos (cópias das fixtures) não precisam dos dados do cliente;
    // os casos (D) convertem as imagens reais pelo GRF e são ignorados sem a pasta de dados.
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public class RoEquipmentSkinImporterTests
    {
        const string AssetPath = RoImportTestRoot.Folder + "/EquipmentSkin.asset";
        const string Basic = RoEquipmentSkinImporter.BasicFolder;

        // Peça (campo do EquipmentSkin) e arquivo de origem.
        static readonly (string Field, string File)[] Table =
        {
            ("Background", Basic + "equipwin_bg2"), ("SpecialBackground", Basic + "equipwin_special"),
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

        static Sprite Value(EquipmentSkin skin, string field) => (Sprite)typeof(EquipmentSkin).GetField(field).GetValue(skin);

        // Opções que leem os dados reais do cliente, com saída e registro descartáveis.
        RoImportOptions RealSourceOptions()
        {
            string root = RoSourceLocation.Resolve();
            if (!Directory.Exists(root)) Assert.Ignore($"source data folder not found: {root}");
            return new RoImportOptions { Roots = _options.Roots, LedgerFolder = _options.LedgerFolder };
        }

        void AssertEveryPieceFilled(EquipmentSkin skin)
        {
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
        public void Table_CoversEverySpritePieceOfTheSkin()
        {
            var fields = typeof(EquipmentSkin).GetFields(BindingFlags.Public | BindingFlags.Instance)
                .Where(f => f.FieldType == typeof(Sprite)).Select(f => f.Name);

            CollectionAssert.AreEquivalent(fields, Table.Select(p => p.Field));
            CollectionAssert.AreEquivalent(Table.Select(p => p.File), RoEquipmentSkinImporter.SourceFiles());
        }

        [Test]
        public void EveryPiece_GetsTheSpriteOfItsSource_NeverThePlaceholder_AndTheAssetIsSaved()
        {
            RoEquipmentSkinImporter.Run(_options, AssetPath);

            AssertEveryPieceFilled(AssetDatabase.LoadAssetAtPath<EquipmentSkin>(AssetPath));
        }

        [Test]
        public void MissingSource_LeavesThePieceNull_WithOneWarning()
        {
            File.Delete(Piece(Basic + "equipwin_special"));
            LogAssert.Expect(LogType.Warning, new Regex(@"\[EquipmentSkin\].*equipwin_special"));

            var skin = RoEquipmentSkinImporter.Run(_options, AssetPath);

            // Assert.IsTrue com ==: um Sprite destruído ou ausente conta como nulo para a Unity.
            Assert.IsTrue(skin.SpecialBackground == null, "ausente");
            Assert.IsTrue(skin.Background != null);
        }

        [Test]
        public void CorruptSource_LeavesThePieceNull_WithOneWarning()
        {
            File.Copy(Path.Combine(RoFolderSourceTests.FixtureRoot, "texture", "corrupt.bmp"),
                Piece(Basic + "equipwin_bg2"), true);
            LogAssert.Expect(LogType.Warning, new Regex(@"\[EquipmentSkin\].*equipwin_bg2"));

            var skin = RoEquipmentSkinImporter.Run(_options, AssetPath);

            Assert.IsTrue(skin.Background == null, "corrompida");
            Assert.IsTrue(skin.SpecialBackground != null);
        }

        [Test]
        public void RunningAgain_UpdatesTheSameAsset_AndClearsAPieceThatVanished()
        {
            var first = RoEquipmentSkinImporter.Run(_options, AssetPath);
            string guid = AssetDatabase.AssetPathToGUID(AssetPath);
            File.Delete(Piece(Basic + "equipwin_special"));
            LogAssert.Expect(LogType.Warning, new Regex(@"\[EquipmentSkin\].*equipwin_special"));

            var second = RoEquipmentSkinImporter.Run(_options, AssetPath);

            Assert.AreSame(first, second);
            Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(AssetPath));
            Assert.IsTrue(second.SpecialBackground == null);
            Assert.IsTrue(second.Background != null);
        }

        [Test] // (D)
        public void RealClientImages_ConvertThroughTheGrf()
        {
            var skin = RoEquipmentSkinImporter.Run(RealSourceOptions(), AssetPath);

            AssertEveryPieceFilled(skin);
        }

        [Test] // (D)
        public void RealClientImages_SecondRun_IsIdentical()
        {
            var options = RealSourceOptions();
            var first = RoEquipmentSkinImporter.Run(options, AssetPath);
            string file = RoImportTestRoot.FullPath(AssetPath);
            byte[] before = File.ReadAllBytes(file);

            var second = RoEquipmentSkinImporter.Run(options, AssetPath);

            Assert.AreSame(first, second);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(file));
            AssertEveryPieceFilled(second);
        }
    }
}
