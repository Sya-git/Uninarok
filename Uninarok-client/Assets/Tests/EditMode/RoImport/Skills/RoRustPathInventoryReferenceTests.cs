using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.RoImport.Core.Skills;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Catalog;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.RoImport.Editor.Skills;
using Uninarok.RoImport.Editor.Ui;

namespace Uninarok.RoImport.Tests
{
    /// <summary>
    /// PLAN-0014 4.10 (FR-12): o inventário gerado da cópia local do rustnarok-client com os dados de trabalho, sempre
    /// num arquivo temporário.
    /// </summary>
    [Category("NeedsRefs")]
    [Category("NeedsData")]
    public class RoRustPathInventoryReferenceTests
    {
        string _temp;
        string _effectsTxt;
        string _markdown;
        string[] _lines;

        [OneTimeSetUp]
        public void Generate()
        {
            string project = Path.GetDirectoryName(Application.dataPath) ?? ".";
            _effectsTxt = Path.GetFullPath(Path.Combine(project, RoImportSettings.instance.EffectsTxtPath));
            if (!File.Exists(_effectsTxt)) Assert.Ignore("a cópia local do effects.txt não existe: " + _effectsTxt);
            if (!Directory.Exists(RoSourceLocation.Resolve())) Assert.Ignore("sem os dados de trabalho: " + RoSourceLocation.Resolve());

            _temp = Path.Combine(Path.GetTempPath(), "ro-rust-paths-" + Guid.NewGuid().ToString("N"));
            string output = Path.Combine(_temp, "paths.md");
            RoRustPathInventoryTool.Run(null, output);
            _markdown = File.ReadAllText(output);
            _lines = _markdown.Split('\n');
        }

        [OneTimeTearDown]
        public void Delete()
        {
            if (_temp != null && Directory.Exists(_temp)) Directory.Delete(_temp, true);
        }

        [Test]
        public void Fr12_KnownTextures_HaveOriginAndPresence()
        {
            var names = new[] { "ring_blue.tga", "thunder_center.bmp" }
                .Concat("abcdef".Select(c => "thunder_ball_" + c + ".bmp"))
                .Concat(Enumerable.Range(1, 6).Select(i => "불화살" + i + ".tga"));
            foreach (string name in names)
            {
                string start = "| `" + RoPathText("texture/effect/" + name) + "` |";
                string row = _lines.SingleOrDefault(l => l.StartsWith(start, StringComparison.Ordinal));
                Assert.IsNotNull(row, name);
                StringAssert.IsMatch(@"\| (sim|não) \| \S.*\.rs.* \|$", row);
            }
        }

        [Test]
        public void Fr12_TestOnlyText_IsNotListed_AndThePatternsAndRevisionAre()
        {
            StringAssert.DoesNotContain("`" + RoPathText("texture/effect/a.bmp") + "`", _markdown);
            StringAssert.Contains("- Commit: `" + RoEffectsTxtRevision.Read(_effectsTxt) + "`", _markdown);

            int section = Array.IndexOf(_lines, "## Caminhos montados em tempo de execução");
            Assert.GreaterOrEqual(section, 0);
            Assert.IsTrue(_lines.Skip(section).Any(l => l.StartsWith("| `", StringComparison.Ordinal)), "sem padrões");
        }

        [Test]
        public void Fr12_SameContent_IsNotRewritten_EvenWithCrLf()
        {
            string output = Path.Combine(_temp, "again.md");
            File.WriteAllText(output, _markdown.Replace("\n", "\r\n"));
            var old = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(output, old);

            RoRustPathInventoryTool.Run(null, output);

            Assert.AreEqual(old, File.GetLastWriteTimeUtc(output));
        }

        [Test]
        public void Fr12_WithoutTheLocalCopyOrTheData_WarnsAndWritesNothing()
        {
            string output = Path.Combine(_temp, "none.md");

            LogAssert.Expect(LogType.Warning, new Regex(@"\[RoRustPaths\] .*local copy"));
            RoRustPathInventoryTool.Run(new RoImportOptions { EffectsTxtPath = Path.Combine(_temp, "missing", "effects.txt") }, output);

            LogAssert.Expect(LogType.Warning, new Regex(@"\[RoRustPaths\] .*working data folder"));
            RoRustPathInventoryTool.Run(new RoImportOptions { Source = new RoFolderSource(Path.Combine(_temp, "no-data")) }, output);

            Assert.IsFalse(File.Exists(output));
        }

        [Test]
        public void Fr12_AnUnreadableSource_AbortsWithoutWriting()
        {
            string folder = Path.Combine(_temp, "locked");
            Directory.CreateDirectory(folder);
            string source = Path.Combine(folder, "locked.rs");
            File.WriteAllText(source, "const A: &str = \"x.bmp\";");
            string output = Path.Combine(_temp, "partial.md");

            using (new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                LogAssert.Expect(LogType.Error, new Regex(@"\[RoRustPaths\] cannot read .*locked\.rs"));
                RoRustPathInventoryTool.Run(new RoImportOptions { EffectsTxtPath = Path.Combine(folder, "effects.txt") }, output);
            }

            Assert.IsFalse(File.Exists(output));
        }

        static string RoPathText(string path) => Core.Paths.RoPath.Parse(path).Canonical;
    }
}
