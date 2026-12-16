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
    // SPEC-0031 FR-1; PLAN-0031 4.8 e 6. Todos os casos são (D): convertem as imagens reais pelo GRF e são ignorados sem a
    // pasta de dados. A origem mostra só as cinco marcas e cadeados, para converter pouco; as peças de abas e botões ficam
    // nulas nestes casos. A saída vai para a pasta descartável, nunca para Data/UI/PartySkin.asset.
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public class RoPartySkinImporterTests
    {
        const string AssetPath = RoImportTestRoot.Folder + "/PartySkin.asset";
        const string Basic = RoPartySkinImporter.BasicFolder;

        static readonly (string Name, Func<PartySkin, Sprite> Get, string File)[] Table =
        {
            ("LeaderMark", s => s.LeaderMark, Basic + "grp_leader"),
            ("OnlineMark", s => s.OnlineMark, Basic + "grp_online"),
            ("OfflineMark", s => s.OfflineMark, Basic + "grp_offline"),
            ("LockClosed", s => s.LockClosed, Basic + "lock_dragwnd"),
            ("LockOpen", s => s.LockOpen, Basic + "unlock_dragwnd"),
        };

        // O GRF real restrito aos arquivos dados: o resto conta como ausente, sem precisar de fixture.
        sealed class OnlyFilesSource : IRoSource
        {
            readonly IRoSource _inner;
            readonly HashSet<string> _visible;

            public OnlyFilesSource(IRoSource inner, IEnumerable<string> files)
            {
                _inner = inner;
                _visible = new HashSet<string>(files.Select(f => SourcePath(f).Canonical), StringComparer.Ordinal);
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

        static RoPath SourcePath(string file) => RoPath.Parse(file + ".bmp");

        // Aponta a origem da execução para os arquivos dados do GRF do cliente.
        void UseClientFiles(IEnumerable<string> files)
        {
            string root = RoSourceLocation.Resolve();
            if (!Directory.Exists(root)) Assert.Ignore($"source data folder not found: {root}");
            _options.Source = new OnlyFilesSource(new RoFolderSource(root), files);
        }

        void AssertFilled(PartySkin skin, string name, Func<PartySkin, Sprite> get, string file)
        {
            Sprite sprite = get(skin);
            // Assert.IsTrue com !=: um Sprite destruído ou ausente conta como nulo para a Unity.
            Assert.IsTrue(sprite != null, name);
            Assert.AreEqual(RoOutputPaths.Texture(_options.Roots, SourcePath(file)), AssetDatabase.GetAssetPath(sprite), name);
        }

        void AssertEveryPieceFilled(PartySkin skin)
        {
            Assert.IsNotNull(skin);
            Assert.IsFalse(EditorUtility.IsDirty(skin));
            foreach (var (name, get, file) in Table) AssertFilled(skin, name, get, file);
        }

        [Test, Ignore("pending T4.3")] // (D)
        public void RealClientImages_MarksAndLock_Convert_AndTheAssetIsSaved()
        {
            UseClientFiles(Table.Select(p => p.File));

            RoPartySkinImporter.Run(_options, AssetPath);

            AssertEveryPieceFilled(AssetDatabase.LoadAssetAtPath<PartySkin>(AssetPath));
        }

        [Test, Ignore("pending T4.3")] // (D)
        public void MissingSource_LeavesThePieceNull_WithoutError()
        {
            string hidden = Basic + "grp_offline";
            UseClientFiles(Table.Select(p => p.File).Where(f => f != hidden));
            LogAssert.Expect(LogType.Warning, new Regex(@"\[PartySkin\].*grp_offline\.bmp"));

            var skin = RoPartySkinImporter.Run(_options, AssetPath);

            foreach (var (name, get, file) in Table)
            {
                if (file == hidden) Assert.IsTrue(get(skin) == null, name);
                else AssertFilled(skin, name, get, file);
            }
        }

        [Test, Ignore("pending T4.3")] // (D)
        public void RealClientImages_SecondRun_IsIdentical()
        {
            UseClientFiles(Table.Select(p => p.File));
            var first = RoPartySkinImporter.Run(_options, AssetPath);
            string file = RoImportTestRoot.FullPath(AssetPath);
            byte[] before = File.ReadAllBytes(file);

            var second = RoPartySkinImporter.Run(_options, AssetPath);

            Assert.AreSame(first, second);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(file));
            AssertEveryPieceFilled(second);
        }
    }
}
