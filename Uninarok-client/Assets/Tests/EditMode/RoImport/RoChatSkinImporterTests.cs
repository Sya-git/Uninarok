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

namespace Uninarok.RoImport.Tests
{
    // SPEC-0022 FR-1; PLAN-0022 4.6 e 6. Imagens sintéticas (cópias das fixtures): não precisa dos dados do cliente. Escritos
    // antes do código (T4.1), por reflexão: o ChatSkin tem um campo Sprite por peça.
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public class RoChatSkinImporterTests
    {
        const string AssetPath = RoImportTestRoot.Folder + "/ChatSkin.asset";
        const string Basic = "texture/유저인터페이스/basic_interface/";

        static readonly string[] Files =
        {
            "chatwin0_bg", "chatwin1_left", "chatwin1_mid", "chatwin1_right", "chatwin1_line", "chat_tab_0", "chat_tab_1",
            "dialog_bg", "dialog_bg2", "dialog_btn0", "dialog_btn1", "dialog_btn2", "dialog_his", "dialog_left", "dialog_mid",
            "dialog_resize", "dialog_right", "chatmode_on", "chatmode_off", "dialbtn_his", "dialbtn_his0", "dialbtn_opt",
            "dialbtn_opt0", "battle_option2_a", "battle_option2_b", "lock_dragwnd", "unlock_dragwnd",
        };

        RoImportOptions _options;
        string _temp;

        [SetUp]
        public void SetUp()
        {
            var roots = RoImportTestRoot.Create();
            _temp = Path.Combine(Path.GetTempPath(), "RoImportTests", Guid.NewGuid().ToString("N"));
            string image = Path.Combine(RoFolderSourceTests.FixtureRoot, "texture", "유저인터페이스", "button.bmp");
            foreach (string file in Files)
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

        string Piece(string file) => Path.Combine(_temp, Basic + file + ".bmp");

        string Output(string file) => RoOutputPaths.Texture(_options.Roots, RoPath.Parse(Basic + file + ".bmp"));

        static Type Importer
        {
            get
            {
                var type = typeof(RoInventorySkinImporter).Assembly.GetType("Uninarok.RoImport.Editor.Ui.RoChatSkinImporter");
                Assert.IsNotNull(type, "sem o tipo Uninarok.RoImport.Editor.Ui.RoChatSkinImporter");
                return type;
            }
        }

        // Run(RoImportOptions, string), como os outros importadores de skin.
        ScriptableObject Run()
        {
            var run = Importer.GetMethod("Run", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(run, "RoChatSkinImporter.Run");
            return (ScriptableObject)run.Invoke(null, new object[] { _options, AssetPath });
        }

        // Os caminhos dos sprites que o skin referencia.
        static string[] Referenced(ScriptableObject skin) => skin.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance)
            .Where(f => f.FieldType == typeof(Sprite))
            .Select(f => (Sprite)f.GetValue(skin))
            .Where(s => s != null)
            .Select(s => AssetDatabase.GetAssetPath(s)).ToArray();

        [Test]
        public void EveryPiece_IsReferencedByTheSkin_NeverThePlaceholder_AndTheAssetIsSaved()
        {
            var skin = Run();

            Assert.AreSame(skin, AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetPath));
            Assert.AreEqual("ChatSkin", skin.GetType().Name);
            Assert.IsFalse(EditorUtility.IsDirty(skin));
            CollectionAssert.AreEquivalent(Files.Select(Output), Referenced(skin));
        }

        [Test]
        public void MissingSource_LeavesThePieceNull_WithAWarning()
        {
            File.Delete(Piece("chat_tab_1"));
            LogAssert.Expect(LogType.Warning, new Regex("chat_tab_1"));

            var referenced = Referenced(Run());

            CollectionAssert.AreEquivalent(Files.Where(f => f != "chat_tab_1").Select(Output), referenced);
        }

        [Test]
        public void TheProjectAsset_ReferencesEveryPiece()
        {
            var skin = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/UI/ChatSkin.asset");
            Assert.IsNotNull(skin, "Data/UI/ChatSkin.asset");

            CollectionAssert.AreEquivalent(Files, Referenced(skin).Select(Path.GetFileNameWithoutExtension));
        }
    }
}
