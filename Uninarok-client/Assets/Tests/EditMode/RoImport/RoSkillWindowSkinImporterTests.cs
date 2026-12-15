using System;
using System.IO;
using System.Linq;
using System.Reflection;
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
    // SPEC-0019 FR-1, FR-4, FR-9; PLAN-0019 4.7 e 6. Imagens sintéticas (cópias das fixtures): não precisa dos dados do cliente.
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public class RoSkillWindowSkinImporterTests
    {
        const string AssetPath = RoImportTestRoot.Folder + "/SkillWindowSkin.asset";
        const string Basic = RoSkillWindowSkinImporter.BasicFolder;
        const string Root = RoSkillWindowSkinImporter.UiFolder;

        // Peça (campo do SkillWindowSkin, com o índice nos vetores de botão) e arquivo de origem, pela tabela do plano.
        static readonly (string Field, int Index, string File)[] Table =
        {
            ("EmptyCell", -1, Basic + "no_skill"),
            ("ArrowLeft", -1, Basic + "arw_left"), ("ArrowRight", -1, Basic + "arw_right"), ("ArrowRightOn", -1, Basic + "arw_right_on"),
            ("LevelUp", -1, Basic + "skill_up_a"), ("LevelUpOver", -1, Basic + "skill_up_b"), ("LevelUpPressed", -1, Basic + "skill_up_c"),
            ("ScrollUp", -1, Root + "scroll0up"), ("ScrollTrack", -1, Root + "scroll0mid"), ("ScrollDown", -1, Root + "scroll0down"),
            ("ThumbTop", -1, Root + "scroll0bar_up"), ("ThumbMid", -1, Root + "scroll0bar_mid"), ("ThumbBottom", -1, Root + "scroll0bar_down"),
            ("CastInfo", -1, Root + "skilldelayinfo/btn_sd_normal"), ("CastInfoOver", -1, Root + "skilldelayinfo/btn_sd_over"),
            ("CastInfoPressed", -1, Root + "skilldelayinfo/btn_sd_pressed"),
            ("ButtonNormal", 0, Basic + "btn_out_left"), ("ButtonNormal", 1, Basic + "btn_out_mid"), ("ButtonNormal", 2, Basic + "btn_out_right"),
            ("ButtonOver", 0, Basic + "btn_over_left"), ("ButtonOver", 1, Basic + "btn_over_mid"), ("ButtonOver", 2, Basic + "btn_over_right"),
            ("ButtonPressed", 0, Basic + "btn_press_left"), ("ButtonPressed", 1, Basic + "btn_press_mid"), ("ButtonPressed", 2, Basic + "btn_press_right"),
            ("ButtonDisabled", 0, Basic + "btn_disable_left"), ("ButtonDisabled", 1, Basic + "btn_disable_mid"), ("ButtonDisabled", 2, Basic + "btn_disable_right"),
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

        static Sprite Value(SkillWindowSkin skin, string field, int index)
        {
            object value = typeof(SkillWindowSkin).GetField(field).GetValue(skin);
            return index < 0 ? (Sprite)value : ((Sprite[])value)[index];
        }

        [Test]
        public void Table_CoversEverySpritePieceOfTheSkin()
        {
            var fields = typeof(SkillWindowSkin).GetFields(BindingFlags.Public | BindingFlags.Instance)
                .Where(f => f.FieldType == typeof(Sprite) || f.FieldType == typeof(Sprite[])).Select(f => f.Name);

            CollectionAssert.AreEquivalent(fields.Distinct(), Table.Select(p => p.Field).Distinct());
            CollectionAssert.AreEquivalent(Table.Select(p => p.File), RoSkillWindowSkinImporter.SourceFiles());
        }

        [Test]
        public void EveryPiece_GetsTheSpriteOfItsSource_NeverThePlaceholder_AndTheAssetIsSaved()
        {
            RoSkillWindowSkinImporter.Run(_options, AssetPath);

            var skin = AssetDatabase.LoadAssetAtPath<SkillWindowSkin>(AssetPath);
            Assert.IsNotNull(skin);
            Assert.IsFalse(EditorUtility.IsDirty(skin));
            foreach (var (field, index, file) in Table)
            {
                string path = AssetDatabase.GetAssetPath(Value(skin, field, index));
                Assert.AreEqual(Output(file), path, field + index);
                StringAssert.DoesNotContain("_placeholders", path, "textura magenta");
            }
        }

        [Test]
        public void MissingOrCorruptSource_LeavesThePieceNull_WithOneWarningEach()
        {
            File.Delete(Piece(Basic + "arw_left"));
            File.Copy(Path.Combine(RoFolderSourceTests.FixtureRoot, "texture", "corrupt.bmp"), Piece(Root + "scroll0mid"), true);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[SkillWindowSkin\].*arw_left"));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[SkillWindowSkin\].*scroll0mid"));

            var skin = RoSkillWindowSkinImporter.Run(_options, AssetPath);

            // Assert.IsTrue com ==: um Sprite destruído ou ausente conta como nulo para a Unity.
            Assert.IsTrue(skin.ArrowLeft == null, "ausente");
            Assert.IsTrue(skin.ScrollTrack == null, "corrompida");
            Assert.IsTrue(skin.ArrowRight != null);
            Assert.IsTrue(skin.ButtonNormal[1] != null);
        }

        [Test]
        public void RunningAgain_UpdatesTheSameAsset_AndClearsAPieceThatVanished()
        {
            var first = RoSkillWindowSkinImporter.Run(_options, AssetPath);
            string guid = AssetDatabase.AssetPathToGUID(AssetPath);
            File.Delete(Piece(Basic + "btn_over_mid"));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"btn_over_mid"));

            var second = RoSkillWindowSkinImporter.Run(_options, AssetPath);

            Assert.AreSame(first, second);
            Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(AssetPath));
            Assert.IsTrue(second.ButtonOver[1] == null);
            Assert.IsTrue(second.ButtonOver[0] != null);
        }
    }
}
