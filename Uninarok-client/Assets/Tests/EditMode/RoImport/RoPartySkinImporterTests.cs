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
using Uninarok.World.UI.Social;

namespace Uninarok.RoImport.Tests
{
    // SPEC-0031 FR-1, FR-18, FR-19, FR-21, FR-22; PLAN-0031 4.8 e 6. Todos os casos são (D): convertem as imagens reais pelo
    // GRF e são ignorados sem a pasta de dados. A origem mostra só os arquivos da tabela e os ícones de duas classes, para
    // converter pouco. A saída vai para a pasta descartável, nunca para Data/UI/PartySkin.asset.
    [NoAutoStaticsCleanup] // tabelas somente leitura, nada a reiniciar
    public class RoPartySkinImporterTests
    {
        const string AssetPath = RoImportTestRoot.Folder + "/PartySkin.asset";
        const string Renewal = "texture/유저인터페이스/renewalparty/";
        const string Basic = "texture/유저인터페이스/basic_interface/";

        const string Crown = Renewal + "ico_partycrown.bmp";

        static readonly (string Name, Func<PartySkin, Sprite> Get, string File)[] Pieces =
        {
            ("Crown", s => s.Crown, Crown),
            ("BadgeMe", s => s.BadgeMe, Renewal + "icon_party_me.bmp"),
            ("BadgeOn", s => s.BadgeOn, Renewal + "icon_party_on.bmp"),
            ("BadgeOff", s => s.BadgeOff, Renewal + "icon_party_off.bmp"),
            ("FriendArtTop", s => s.FriendArtTop, Renewal + "img_friend1.bmp"),
            ("FriendArtBottom", s => s.FriendArtBottom, Renewal + "img_friend2.bmp"),
            ("MiniBackground", s => s.MiniBackground, Renewal + "img_partymini_bg.tga"),
            ("TitleLeft", s => s.TitleLeft, Basic + "titlebar_left.bmp"),
            ("TitleMid", s => s.TitleMid, Basic + "titlebar_mid.bmp"),
            ("TitleRight", s => s.TitleRight, Basic + "titlebar_right.bmp"),
            ("BarLeft", s => s.BarLeft, Basic + "btnbar_left.bmp"),
            ("BarMid", s => s.BarMid, Basic + "btnbar_mid.bmp"),
            ("BarRight", s => s.BarRight, Basic + "btnbar_right.bmp"),
        };

        static readonly string[] Buttons =
        {
            "mesbtn_01", "mesbtn_02", "mesbtn_03", "mesbtn_04", "mesbtn_05", "mesbtn_06", "mesbtn_07", "mesbtn_09",
            "mesbtn_010", "mesbtn_011", "mesbtn_partymaster_01",
        };

        // Só estes botões têm arte _disable no cliente; a falta nos outros é normal.
        static readonly string[] ButtonsWithDisable = { "mesbtn_01", "mesbtn_03" };

        // Classe 0 só tem o nome padrão; a 23 tem também o icon_jobs23_die, fora do padrão.
        const string Job0 = Renewal + "icon_jobs_0.bmp";
        const string Job0Die = Renewal + "icon_jobs_0_die.bmp";
        const string Job23 = Renewal + "icon_jobs_23.bmp";
        const string Job23Die = Renewal + "icon_jobs_23_die.bmp";
        const string Job23DieOddName = Renewal + "icon_jobs23_die.bmp";

        // O GRF real restrito aos arquivos dados: o resto conta como ausente, sem precisar de fixture.
        sealed class OnlyFilesSource : IRoSource
        {
            readonly IRoSource _inner;
            readonly HashSet<string> _visible;

            public OnlyFilesSource(IRoSource inner, IEnumerable<string> files)
            {
                _inner = inner;
                _visible = new HashSet<string>(files.Select(f => RoPath.Parse(f).Canonical), StringComparer.Ordinal);
            }

            public bool TryGetFile(RoPath path, out RoSourceFile file)
            {
                if (_visible.Contains(path.Canonical)) return _inner.TryGetFile(path, out file);
                file = default;
                return false;
            }

            public IEnumerable<RoPath> Enumerate(string folderPrefix) =>
                _inner.Enumerate(folderPrefix).Where(p => _visible.Contains(p.Canonical));
        }

        RoImportOptions _options;
        string _ledger;
        List<string> _warnings;

        [SetUp]
        public void SetUp()
        {
            _ledger = Path.Combine(Path.GetTempPath(), "RoImportTests", Guid.NewGuid().ToString("N"));
            _options = new RoImportOptions { Roots = RoImportTestRoot.Create(), LedgerFolder = _ledger };
            _warnings = new List<string>();
            Application.logMessageReceived += CollectWarning;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= CollectWarning;
            RoImportTestRoot.Delete();
            if (Directory.Exists(_ledger)) Directory.Delete(_ledger, recursive: true);
        }

        void CollectWarning(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Warning && message.Contains("[PartySkin]")) _warnings.Add(message);
        }

        static string ButtonFile(string button, string state) => Basic + button + state + ".bmp";

        static IEnumerable<string> ButtonFiles()
        {
            foreach (string button in Buttons)
            {
                yield return ButtonFile(button, "");
                yield return ButtonFile(button, "_a");
                yield return ButtonFile(button, "_b");
                if (ButtonsWithDisable.Contains(button)) yield return ButtonFile(button, "_disable");
            }
        }

        static IEnumerable<string> AllFiles() =>
            Pieces.Select(p => p.File).Concat(ButtonFiles()).Concat(new[] { Job0, Job0Die, Job23, Job23Die, Job23DieOddName });

        // Aponta a origem da execução para os arquivos dados do GRF do cliente e roda o importador.
        PartySkin Import(IEnumerable<string> files)
        {
            string root = RoSourceLocation.Resolve();
            if (!Directory.Exists(root)) Assert.Ignore($"source data folder not found: {root}");
            _options.Source = new OnlyFilesSource(new RoFolderSource(root), files);
            return RoPartySkinImporter.Run(_options, AssetPath);
        }

        // file nulo: a peça tem de estar vazia.
        void AssertSprite(string file, Sprite sprite, string name)
        {
            // Assert.IsTrue com ==/!=: um Sprite destruído ou ausente conta como nulo para a Unity.
            if (file == null)
            {
                Assert.IsTrue(sprite == null, name);
                return;
            }

            Assert.IsTrue(sprite != null, name);
            Assert.AreEqual(RoOutputPaths.Texture(_options.Roots, RoPath.Parse(file)), AssetDatabase.GetAssetPath(sprite), name);
        }

        void AssertJob(PartySkin skin, int job, string alive, string dead)
        {
            Assert.IsTrue(skin.TryGetJob(job, out PartyJobArt art), $"job {job}");
            Assert.AreEqual(job, art.Id);
            AssertSprite(alive, art.Alive, $"job {job} alive");
            AssertSprite(dead, art.Dead, $"job {job} dead");
        }

        // Os campos dos botões são achados pelo sufixo Normal (com Over, Pressed e Disabled ao lado), sem fixar o nome de cada um.
        void AssertButtons(PartySkin skin)
        {
            var serialized = new SerializedObject(skin);
            var prefixes = new Dictionary<string, string>(StringComparer.Ordinal); // caminho da arte normal -> prefixo do campo
            SerializedProperty property = serialized.GetIterator();
            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference || !property.propertyPath.EndsWith("Normal")) continue;
                if (property.objectReferenceValue == null) continue;
                prefixes[AssetDatabase.GetAssetPath(property.objectReferenceValue)] =
                    property.propertyPath.Substring(0, property.propertyPath.Length - "Normal".Length);
            }

            Assert.AreEqual(Buttons.Length, prefixes.Count, "botões");
            foreach (string button in Buttons)
            {
                string normal = RoOutputPaths.Texture(_options.Roots, RoPath.Parse(ButtonFile(button, "")));
                Assert.IsTrue(prefixes.TryGetValue(normal, out string prefix), button);

                Sprite State(string state)
                {
                    SerializedProperty found = serialized.FindProperty(prefix + state);
                    Assert.IsNotNull(found, $"{button} {state}");
                    return found.objectReferenceValue as Sprite;
                }

                AssertSprite(ButtonFile(button, "_a"), State("Over"), $"{button} Over");
                AssertSprite(ButtonFile(button, "_b"), State("Pressed"), $"{button} Pressed");
                AssertSprite(ButtonsWithDisable.Contains(button) ? ButtonFile(button, "_disable") : null,
                    State("Disabled"), $"{button} Disabled");
            }
        }

        void AssertEveryPieceFilled(PartySkin skin)
        {
            Assert.IsNotNull(skin);
            Assert.IsFalse(EditorUtility.IsDirty(skin));
            foreach (var (name, get, file) in Pieces) AssertSprite(file, get(skin), name);
            AssertButtons(skin);
            AssertBarFill(skin);
            AssertJob(skin, 0, Job0, Job0Die);
            AssertJob(skin, 23, Job23, Job23Die);
        }

        // FR-21, D18: BarFill é uma coluna de 1 x 20 de mesbtn_01, sub-sprite do próprio PartySkin.
        void AssertBarFill(PartySkin skin)
        {
            Assert.IsTrue(skin.BarFill != null, "BarFill");
            Assert.AreEqual(1f, skin.BarFill.rect.width, "BarFill largura");
            Assert.AreEqual(20f, skin.BarFill.rect.height, "BarFill altura");
            Assert.AreEqual(RoOutputPaths.Texture(_options.Roots, RoPath.Parse(ButtonFile("mesbtn_01", ""))),
                AssetDatabase.GetAssetPath(skin.BarFill.texture), "BarFill textura");
            Assert.AreEqual(AssetDatabase.GetAssetPath(skin), AssetDatabase.GetAssetPath(skin.BarFill), "BarFill é sub-asset");
        }

        [Test] // (D)
        public void RealClientImages_WholeTable_Converts_AndTheAssetIsSaved()
        {
            Import(AllFiles());

            AssertEveryPieceFilled(AssetDatabase.LoadAssetAtPath<PartySkin>(AssetPath));
        }

        [Test] // (D) FR-18, FR-19
        public void JobIcons_AreGroupedByClass_WithTheDieArt()
        {
            var skin = Import(AllFiles());

            CollectionAssert.AreEquivalent(new[] { 0, 23 }, skin.Jobs.Select(j => j.Id));
            AssertJob(skin, 0, Job0, Job0Die);
            AssertJob(skin, 23, Job23, Job23Die); // o nome padrão vence o fora do padrão
            Assert.IsFalse(skin.TryGetJob(1, out _));
        }

        [Test] // (D) FR-19
        public void JobIcon_NonStandardName_IsUsed_WhenItIsTheOnlyOne()
        {
            var skin = Import(AllFiles().Where(f => f != Job23Die));

            AssertJob(skin, 23, Job23, Job23DieOddName);
        }

        [Test] // (D) FR-21, FR-22
        public void AbsentDisableArt_LeavesDisabledNull_WithoutWarning()
        {
            var skin = Import(AllFiles());

            AssertButtons(skin);
            CollectionAssert.IsEmpty(_warnings); // a tabela inteira está visível: nenhum aviso, nem de _disable
        }

        [Test] // (D)
        public void MissingSource_LeavesThePieceNull_WithoutError()
        {
            LogAssert.Expect(LogType.Warning, new Regex(@"\[PartySkin\].*ico_partycrown"));

            var skin = Import(AllFiles().Where(f => f != Crown));

            foreach (var (name, get, file) in Pieces) AssertSprite(file == Crown ? null : file, get(skin), name);
        }

        [Test] // (D)
        public void RealClientImages_SecondRun_IsIdentical()
        {
            var first = Import(AllFiles());
            string file = RoImportTestRoot.FullPath(AssetPath);
            byte[] before = File.ReadAllBytes(file);

            var second = RoPartySkinImporter.Run(_options, AssetPath);

            Assert.AreSame(first, second);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(file));
            AssertEveryPieceFilled(second);
        }
    }
}
