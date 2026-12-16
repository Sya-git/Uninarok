using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    // SPEC-0025 FR-4, FR-7, FR-9; PLAN-0025 4.3 e 6. Todos os casos de conversão são (D): convertem as imagens reais pelo GRF
    // e são ignorados sem a pasta de dados. A saída vai para a pasta descartável, nunca para Data/UI/BasicInfoSkin.asset.
    [NoAutoStaticsCleanup] // tabelas somente leitura, nada a reiniciar
    public class RoBasicInfoSkinImporterTests
    {
        const string AssetPath = RoImportTestRoot.Folder + "/BasicInfoSkin.asset";
        const string Basic = RoBasicInfoSkinImporter.BasicFolder;
        const string Menu = RoBasicInfoSkinImporter.MenuFolder;

        // Nome do bt_ de cada botão, na ordem da FR-7.
        static readonly string[] ButtonNames =
        {
            "status", "equip", "item", "skill", "party",
            "guild", "quest", "map", "navigation", "option",
            "bank", "rec", "mail", "achievement", "tip",
            "shop", "keyboard", "attendance", "adventureragency", "repute",
            "probability",
        };

        // Peça (nome para a mensagem e leitura no skin) e arquivo de origem (sem extensão é .bmp).
        static readonly (string Name, Func<BasicInfoSkin, Sprite> Get, string File)[] Table = BuildTable();

        static (string, Func<BasicInfoSkin, Sprite>, string)[] BuildTable()
        {
            var table = new List<(string, Func<BasicInfoSkin, Sprite>, string)>
            {
                ("Background", s => s.Background, Basic + "basewin_bg2"),
                ("CompactBackground", s => s.CompactBackground, Basic + "basewin_mini"),
                ("Bar.Left", s => s.Bar.Left, Basic + "gzeblue_left"),
                ("Bar.Mid", s => s.Bar.Mid, Basic + "gzeblue_mid"),
                ("Bar.Right", s => s.Bar.Right, Basic + "gzeblue_right"),
                ("LowBar.Left", s => s.LowBar.Left, Basic + "gzered_left"),
                ("LowBar.Mid", s => s.LowBar.Mid, Basic + "gzered_mid"),
                ("LowBar.Right", s => s.LowBar.Right, Basic + "gzered_right"),
                ("BarTrack.Left", s => s.BarTrack.Left, Basic + "gze_bg_left"),
                ("BarTrack.Mid", s => s.BarTrack.Mid, Basic + "gze_bg_mid"),
                ("BarTrack.Right", s => s.BarTrack.Right, Basic + "gze_bg_right"),
                ("MenuBackground", s => s.MenuBackground, Menu + "bg_menu.tga"),
                ("MenuArrow.Normal", s => s.MenuArrow.Normal, Menu + "bt_menu_normal"),
                ("MenuArrow.Over", s => s.MenuArrow.Over, Menu + "bt_menu_over"),
                ("MenuArrow.Press", s => s.MenuArrow.Press, Menu + "bt_menu_press"),
                ("MenuArrowClose.Normal", s => s.MenuArrowClose.Normal, Menu + "bt_menu_close_normal"),
                ("MenuArrowClose.Over", s => s.MenuArrowClose.Over, Menu + "bt_menu_close_over"),
                ("MenuArrowClose.Press", s => s.MenuArrowClose.Press, Menu + "bt_menu_close_press"),
            };

            for (int i = 0; i < ButtonNames.Length; i++)
            {
                int button = i;
                string name = ButtonNames[i];
                string file = Menu + "bt_" + name;
                table.Add((name + ".Normal", s => s.Buttons[button].Normal, file));
                table.Add((name + ".Press", s => s.Buttons[button].Press, file + "_press"));
                if (name is "status" or "item" or "skill")
                {
                    table.Add((name + ".Alert", s => s.Buttons[button].Alert, file + "_new"));
                    table.Add((name + ".AlertPress", s => s.Buttons[button].AlertPress, file + "_new_press"));
                }
            }

            return table.ToArray();
        }

        // O GRF real sem um arquivo: a peça ausente, sem precisar de fixture.
        sealed class WithoutFileSource : IRoSource
        {
            readonly IRoSource _inner;
            readonly RoPath _hidden;

            public WithoutFileSource(IRoSource inner, RoPath hidden)
            {
                _inner = inner;
                _hidden = hidden;
            }

            public bool TryGetFile(RoPath path, out RoSourceFile file)
            {
                if (path.Canonical != _hidden.Canonical) return _inner.TryGetFile(path, out file);
                file = default;
                return false;
            }

            public IEnumerable<RoPath> Enumerate(string folderPrefix) =>
                _inner.Enumerate(folderPrefix).Where(p => p.Canonical != _hidden.Canonical);
        }

        RoImportOptions _options;
        string _ledger;

        [SetUp]
        public void SetUp()
        {
            _ledger = Path.Combine(Path.GetTempPath(), "RoImportTests", Guid.NewGuid().ToString("N"));
            _options = new RoImportOptions { Roots = RoImportTestRoot.Create(), LedgerFolder = _ledger };
        }

        [TearDown]
        public void TearDown()
        {
            RoImportTestRoot.Delete();
            if (Directory.Exists(_ledger)) Directory.Delete(_ledger, recursive: true);
        }

        static RoPath SourcePath(string file) =>
            RoPath.Parse(file.EndsWith(".tga", StringComparison.Ordinal) ? file : file + ".bmp");

        static string RequireSourceRoot()
        {
            string root = RoSourceLocation.Resolve();
            if (!Directory.Exists(root)) Assert.Ignore($"source data folder not found: {root}");
            return root;
        }

        void AssertFilled(BasicInfoSkin skin, string name, Func<BasicInfoSkin, Sprite> get, string file)
        {
            Sprite sprite = get(skin);
            // Assert.IsTrue com ==: um Sprite destruído ou ausente conta como nulo para a Unity.
            Assert.IsTrue(sprite != null, name);
            Assert.AreEqual(RoOutputPaths.Texture(_options.Roots, SourcePath(file)), AssetDatabase.GetAssetPath(sprite), name);
        }

        void AssertEveryPieceFilled(BasicInfoSkin skin)
        {
            Assert.IsNotNull(skin);
            Assert.IsFalse(EditorUtility.IsDirty(skin));
            Assert.AreEqual(ButtonNames.Length, skin.Buttons.Length);
            foreach (var (name, get, file) in Table) AssertFilled(skin, name, get, file);
        }

        [Test]
        public void Table_MatchesTheSourceFilesOfTheImporter()
        {
            CollectionAssert.AreEqual(
                Table.Select(p => p.File).OrderBy(f => f, StringComparer.Ordinal),
                RoBasicInfoSkinImporter.SourceFiles().OrderBy(f => f, StringComparer.Ordinal));
        }

        [Test] // (D)
        public void RealClientImages_EveryPieceConverts_AndTheAssetIsSaved()
        {
            RequireSourceRoot();

            RoBasicInfoSkinImporter.Run(_options, AssetPath);

            var skin = AssetDatabase.LoadAssetAtPath<BasicInfoSkin>(AssetPath);
            AssertEveryPieceFilled(skin);
            for (int i = 0; i < ButtonNames.Length; i++)
            {
                if (ButtonNames[i] is "status" or "item" or "skill") continue;
                Assert.IsTrue(skin.Buttons[i].Alert == null, ButtonNames[i] + " sem aviso");
                Assert.IsTrue(skin.Buttons[i].AlertPress == null, ButtonNames[i] + " sem aviso");
            }
        }

        [Test] // (D)
        public void MissingSource_LeavesThePieceNull_WithOneWarning()
        {
            string hidden = Menu + "bt_status_new";
            _options.Source = new WithoutFileSource(new RoFolderSource(RequireSourceRoot()), SourcePath(hidden));
            LogAssert.Expect(LogType.Warning, new Regex(@"\[BasicInfoSkin\].*bt_status_new\.bmp"));

            var skin = RoBasicInfoSkinImporter.Run(_options, AssetPath);

            foreach (var (name, get, file) in Table)
            {
                if (file == hidden) Assert.IsTrue(get(skin) == null, name);
                else AssertFilled(skin, name, get, file);
            }
        }

        [Test] // (D)
        public void RealClientImages_SecondRun_IsIdentical()
        {
            RequireSourceRoot();
            var first = RoBasicInfoSkinImporter.Run(_options, AssetPath);
            string file = RoImportTestRoot.FullPath(AssetPath);
            byte[] before = File.ReadAllBytes(file);

            var second = RoBasicInfoSkinImporter.Run(_options, AssetPath);

            Assert.AreSame(first, second);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(file));
            AssertEveryPieceFilled(second);
        }
    }
}
