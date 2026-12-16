using System;
using System.Collections.Generic;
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
    // SPEC-0027 FR-13, FR-14; PLAN-0027 4.8 e 6. Os casos sintéticos (cópias das fixtures) não precisam dos dados do cliente;
    // os casos (D) convertem as imagens reais pelo GRF e são ignorados sem a pasta de dados.
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public class RoEquipBonusSkinImporterTests
    {
        const string AssetPath = RoImportTestRoot.Folder + "/EquipBonusSkin.asset";
        const string Bonus = RoEquipBonusSkinImporter.BonusFolder;
        const string Basic = RoEquipBonusSkinImporter.BasicFolder;

        // Peça (campo do EquipBonusSkin; índice -1 para campo que não é lista) e arquivo de origem.
        static readonly (string Field, int Index, string File)[] Table =
        {
            ("Background", -1, Bonus + "bg"), ("ResizeHandle", -1, Basic + "btn_comparison_resize"),
            ("TabOn", 0, Bonus + "tab_total_on"), ("TabOff", 0, Bonus + "tab_total_off"),
            ("TabOn", 1, Bonus + "tab_category1_on"), ("TabOff", 1, Bonus + "tab_category1_off"),
            ("TabOn", 2, Bonus + "tab_category2_on"), ("TabOff", 2, Bonus + "tab_category2_off"),
            ("TabOn", 3, Bonus + "tab_category3_on"), ("TabOff", 3, Bonus + "tab_category3_off"),
            ("TabOn", 4, Bonus + "tab_category4_on"), ("TabOff", 4, Bonus + "tab_category4_off"),
            ("TabOn", 5, Bonus + "tab_category5_on"), ("TabOff", 5, Bonus + "tab_category5_off"),
            ("TabOn", 6, Bonus + "tab_category6_on"), ("TabOff", 6, Bonus + "tab_category6_off"),
            ("TabOn", 7, Bonus + "tab_category7_on"), ("TabOff", 7, Bonus + "tab_category7_off"),
        };

        RoImportOptions _options;
        string _temp;

        [SetUp]
        public void SetUp()
        {
            var roots = RoImportTestRoot.Create();
            _temp = Path.Combine(Path.GetTempPath(), "RoImportTests", Guid.NewGuid().ToString("N"));
            string image = Path.Combine(RoFolderSourceTests.FixtureRoot, "texture", "유저인터페이스", "button.bmp");
            foreach (var (_, _, file) in Table)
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

        static Sprite Value(EquipBonusSkin skin, string field, int index)
        {
            object value = typeof(EquipBonusSkin).GetField(field).GetValue(skin);
            return index < 0 ? (Sprite)value : ((Sprite[])value)[index];
        }

        // Opções que leem os dados reais do cliente, com saída e registro descartáveis.
        RoImportOptions RealSourceOptions()
        {
            string root = RoSourceLocation.Resolve();
            if (!Directory.Exists(root)) Assert.Ignore($"source data folder not found: {root}");
            return new RoImportOptions { Roots = _options.Roots, LedgerFolder = _options.LedgerFolder };
        }

        void AssertEveryPieceFilled(EquipBonusSkin skin)
        {
            Assert.IsNotNull(skin);
            Assert.IsFalse(EditorUtility.IsDirty(skin));
            foreach (var (field, index, file) in Table)
            {
                string path = AssetDatabase.GetAssetPath(Value(skin, field, index));
                Assert.AreEqual(Output(file), path, $"{field}[{index}]");
                StringAssert.DoesNotContain("_placeholders", path, "textura magenta");
            }
        }

        [Test]
        public void Table_CoversEverySpritePieceOfTheSkin()
        {
            var slots = new List<(string, int)>();
            foreach (var field in typeof(EquipBonusSkin).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (field.FieldType == typeof(Sprite)) slots.Add((field.Name, -1));
                if (field.FieldType == typeof(Sprite[]))
                    for (int i = 0; i < EquipBonusView.TabCount; i++) slots.Add((field.Name, i));
            }

            CollectionAssert.AreEquivalent(slots, Table.Select(p => (p.Field, p.Index)));
            CollectionAssert.AreEquivalent(Table.Select(p => p.File), RoEquipBonusSkinImporter.SourceFiles());
        }

        [Test]
        public void EveryPiece_GetsTheSpriteOfItsSource_NeverThePlaceholder_AndTheAssetIsSaved()
        {
            RoEquipBonusSkinImporter.Run(_options, AssetPath);

            AssertEveryPieceFilled(AssetDatabase.LoadAssetAtPath<EquipBonusSkin>(AssetPath));
        }

        [Test]
        public void MissingSource_LeavesThePieceNull_WithOneWarning()
        {
            File.Delete(Piece(Bonus + "tab_category3_on"));
            LogAssert.Expect(LogType.Warning, new Regex(@"\[EquipBonusSkin\].*tab_category3_on"));

            var skin = RoEquipBonusSkinImporter.Run(_options, AssetPath);

            // Assert.IsTrue com ==: um Sprite destruído ou ausente conta como nulo para a Unity.
            Assert.IsTrue(skin.TabOn[3] == null, "ausente");
            Assert.IsTrue(skin.TabOff[3] != null);
            Assert.IsTrue(skin.TabOn[2] != null);
        }

        [Test]
        public void CorruptSource_LeavesThePieceNull_WithOneWarning()
        {
            File.Copy(Path.Combine(RoFolderSourceTests.FixtureRoot, "texture", "corrupt.bmp"), Piece(Bonus + "bg"), true);
            LogAssert.Expect(LogType.Warning, new Regex(@"\[EquipBonusSkin\].*/bg\.bmp"));

            var skin = RoEquipBonusSkinImporter.Run(_options, AssetPath);

            Assert.IsTrue(skin.Background == null, "corrompida");
            Assert.IsTrue(skin.ResizeHandle != null);
        }

        [Test]
        public void RunningAgain_UpdatesTheSameAsset_AndClearsAPieceThatVanished()
        {
            var first = RoEquipBonusSkinImporter.Run(_options, AssetPath);
            string guid = AssetDatabase.AssetPathToGUID(AssetPath);
            File.Delete(Piece(Basic + "btn_comparison_resize"));
            LogAssert.Expect(LogType.Warning, new Regex(@"\[EquipBonusSkin\].*btn_comparison_resize"));

            var second = RoEquipBonusSkinImporter.Run(_options, AssetPath);

            Assert.AreSame(first, second);
            Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(AssetPath));
            Assert.IsTrue(second.ResizeHandle == null);
            Assert.IsTrue(second.Background != null);
        }

        [Test] // (D)
        public void RealClientImages_ConvertThroughTheGrf()
        {
            var skin = RoEquipBonusSkinImporter.Run(RealSourceOptions(), AssetPath);

            AssertEveryPieceFilled(skin);
        }

        [Test] // (D)
        public void RealClientImages_SecondRun_IsIdentical()
        {
            var options = RealSourceOptions();
            var first = RoEquipBonusSkinImporter.Run(options, AssetPath);
            string file = RoImportTestRoot.FullPath(AssetPath);
            byte[] before = File.ReadAllBytes(file);

            var second = RoEquipBonusSkinImporter.Run(options, AssetPath);

            Assert.AreSame(first, second);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(file));
            AssertEveryPieceFilled(second);
        }
    }
}
