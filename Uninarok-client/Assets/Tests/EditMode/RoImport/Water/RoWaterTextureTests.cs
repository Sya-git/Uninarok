using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.RoImport.Editor.Ui;
using Uninarok.RoImport.Editor.Water;

namespace Uninarok.RoImport.Tests.Water
{
    // TASKS-0006 T11.5 (FR-32; PLAN-0006 4.10): os 32 quadros de cada tipo de água viram um Texture2DArray; um quadro ausente
    // gera um aviso por tipo e nenhum array; a segunda conversão é Skipped. Os testes usam a pasta de dados do owner
    // (texture/워터) e gravam em Assets/__RoImportTests; o caso do quadro ausente copia os arquivos de um tipo para uma raiz
    // temporária sem um deles, sem tocar nos do owner.
    public class RoWaterTextureTests
    {
        const string Category = "NeedsData";

        RoOutputRoots _roots;
        string _temp;

        [SetUp]
        public void SetUp()
        {
            _roots = RoImportTestRoot.Create();
            _temp = Path.Combine(Path.GetTempPath(), "RoImportTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_temp);
        }

        [TearDown]
        public void TearDown()
        {
            RoImportTestRoot.Delete();
            if (Directory.Exists(_temp)) Directory.Delete(_temp, recursive: true);
        }

        static string DataRoot()
        {
            string root = RoSourceLocation.Resolve();
            if (!Directory.Exists(root)) Assert.Ignore($"source data folder not found: {root}");
            if (!Directory.Exists(Path.Combine(root, "texture", "워터"))) Assert.Ignore("texture/워터 not found in the data folder");
            return root;
        }

        RoImportContext Context(string root) => new RoImportContext(new RoFolderSource(root), _roots, Path.Combine(_temp, "ledger"));

        [Test, Category(Category)]
        public void EachTypeFrom0To9_GivesAnArrayOf32Frames([NUnit.Framework.Range(0, 9)] int type)
        {
            var ctx = Context(DataRoot());

            var result = ctx.WaterTexture(type, "test");

            Assert.AreEqual(RoStatus.Created, result.Status, result.Failure?.Message);
            var array = result.Value;
            Assert.IsNotNull(array);
            Assert.AreEqual(RoWaterTextureConverter.FrameCount, array.depth);
            Assert.AreEqual(TextureWrapMode.Repeat, array.wrapMode);
            Assert.AreEqual(FilterMode.Bilinear, array.filterMode);
            Assert.Greater(array.mipmapCount, 1);
            Assert.AreEqual(RoOutputPaths.WaterTexture(_roots, type), UnityEditor.AssetDatabase.GetAssetPath(array));
            Assert.AreEqual(0, ctx.Report.Issues.Count());
        }

        [Test, Category(Category)]
        public void AMissingFrame_WarnsOncePerType_GivesNoArray_AndDoesNotThrow()
        {
            string data = Path.Combine(_temp, "data");
            string folder = Path.Combine(data, "texture", "워터");
            Directory.CreateDirectory(folder);
            foreach (var frame in RoWaterTextureConverter.Frames(0))
            {
                if (frame.FileNameWithoutExtension == "water007") continue;
                File.Copy(Path.Combine(DataRoot(), frame.Canonical.Replace('/', Path.DirectorySeparatorChar)),
                    Path.Combine(folder, Path.GetFileName(frame.Canonical)));
            }
            var ctx = Context(data);

            var first = ctx.WaterTexture(0, "prontera.rsw");
            var second = ctx.WaterTexture(0, "izlude.rsw");

            Assert.AreEqual(RoStatus.Failed, first.Status);
            Assert.IsNull(first.Value);
            Assert.AreEqual(RoStatus.Failed, second.Status);
            var issues = ctx.Report.Issues.Where(i => i.Code == RoIssueCode.WaterTextureMissing).ToArray();
            Assert.AreEqual(1, issues.Length, "one warning per type");
            StringAssert.Contains("water007.jpg", issues[0].Message);
            Assert.IsFalse(UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2DArray>(RoOutputPaths.WaterTexture(_roots, 0)));
        }

        [Test, Category(Category)]
        public void TheSecondConversion_IsSkipped_AndMemoisedWithinTheRun()
        {
            string data = DataRoot();
            var first = Context(data);
            Assert.AreEqual(RoStatus.Created, first.WaterTexture(3).Status);
            Assert.AreEqual(RoStatus.Skipped, first.WaterTexture(3).Status, "memoised within the run");
            first.SaveLedgers();

            var second = Context(data);
            var result = second.WaterTexture(3);
            Assert.AreEqual(RoStatus.Skipped, result.Status);
            Assert.IsNotNull(result.Value);
        }

        // TASKS-0006 T12.2 (FR-32, FR-33, PLAN-0006 4.11): os tipos 10 e 11 dos planos do GND; o tipo 12 não existe. Ignorados até a T12.7.
        [Test, Category(Category), Ignore("pending T12.7")]
        public void TypesTenAndEleven_GiveAnArrayOf32Frames([NUnit.Framework.Range(10, 11)] int type)
        {
            var ctx = Context(DataRoot());

            var result = ctx.WaterTexture(type, "test");

            Assert.AreEqual(RoStatus.Created, result.Status, result.Failure?.Message);
            Assert.AreEqual(RoWaterTextureConverter.FrameCount, result.Value.depth);
            Assert.AreEqual(RoOutputPaths.WaterTexture(_roots, type), UnityEditor.AssetDatabase.GetAssetPath(result.Value));
            Assert.AreEqual(0, ctx.Report.Issues.Count());
        }

        [Test, Category(Category), Ignore("pending T12.7")]
        public void TypeTwelve_IsRefused()
        {
            var ctx = Context(DataRoot());

            var result = ctx.WaterTexture(12, "test");

            Assert.AreEqual(RoStatus.Failed, result.Status);
            Assert.IsNull(result.Value);
            Assert.AreEqual(12, RoWaterTextureConverter.TypeCount, "types 0 to 11");
            Assert.AreEqual(1, ctx.Report.Issues.Count(i => i.Code == RoIssueCode.WaterTextureMissing));
        }
    }
}
