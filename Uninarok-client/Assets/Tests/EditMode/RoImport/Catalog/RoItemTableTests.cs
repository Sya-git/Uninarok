using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.RoImport.Core.Catalog.Tables;
using Uninarok.RoImport.Core.Formats;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.ClientData;
using Uninarok.RoImport.Editor.Pipeline;

namespace Uninarok.RoImport.Tests.Catalog
{
    // TASKS-0008 T2.6 (FR-4, FR-5, FR-12; PLAN-0008 4.2, 4.8): the item table, three fields kept.
    public class RoItemTableTests
    {
        const string Items =
            "tbl = {\n" +
            "\t[1201] = {\n\t\tunidentifiedDisplayName = \"Faca\",\n\t\tunidentifiedResourceName = \"나이프\",\n" +
            "\t\tunidentifiedDescriptionName = { \"a\", \"b\" },\n\t\tidentifiedResourceName = \"나이프\",\n\t\tslotCount = 3,\n\t\tClassNum = 1,\n\t\tcostume = false\n\t},\n" +
            "\t[501] = {\n\t\tunidentifiedResourceName = \"빨간포션\",\n\t\tidentifiedResourceName = \"빨간포션\",\n\t\tClassNum = 0\n\t},\n" +
            "\t[9] = { identifiedDisplayName = \"no sprite\" }\n" +
            "}";

        [Test]
        public void KeepsTheThreeFieldsAndSortsTheIds()
        {
            Assert.That(RoItemTable.TryRead(Items, "iteminfo_new.lub", out var t, out string reason), Is.True, reason);
            CollectionAssert.AreEqual(new[] { 9, 501, 1201 }, t.ItemIds);
            Assert.That(t.TryGet(1201, out var knife), Is.True);
            Assert.That(knife.IdentifiedResource, Is.EqualTo("나이프"));
            Assert.That(knife.ClassNum, Is.EqualTo(1));
            Assert.That(ReferenceEquals(knife.IdentifiedResource, knife.UnidentifiedResource), Is.True, "resource names are shared");
            Assert.That(t.TryGet(9, out var none) && none.IdentifiedResource == null && none.ClassNum == 0, Is.True);
            Assert.That(t.TryGet(12345, out _), Is.False);
        }

        // SPEC-0021 FR-9, FR-13 (plano §4.2): nomes mostrados e slotCount.
        [Test]
        public void RoItemTable_ReadsNamesAndSlots()
        {
            const string lua =
                "tbl = {\n" +
                "\t[1201] = {\n\t\tunidentifiedDisplayName = \"Adaga\",\n\t\tidentifiedDisplayName = \"Faca\",\n" +
                "\t\tidentifiedDescriptionName = { \"a\", \"b\" },\n\t\tslotCount = 3,\n\t\tClassNum = 1\n\t},\n" +
                "\t[501] = { identifiedDisplayName = \"Poção Vermelha\" }\n" +
                "}";

            Assert.That(RoItemTable.TryRead(lua, "iteminfo_new.lub", out var t, out string reason), Is.True, reason);
            Assert.That(t.TryGet(1201, out var knife), Is.True);
            Assert.That(knife.IdentifiedName, Is.EqualTo("Faca"));
            Assert.That(knife.UnidentifiedName, Is.EqualTo("Adaga"));
            Assert.That(knife.SlotCount, Is.EqualTo(3));
            Assert.That(knife.ClassNum, Is.EqualTo(1));

            Assert.That(t.TryGet(501, out var potion), Is.True);
            Assert.That(potion.IdentifiedName, Is.EqualTo("Poção Vermelha"));
            Assert.That(potion.UnidentifiedName, Is.Null);
            Assert.That(potion.SlotCount, Is.Zero);
        }

        // SPEC-0026 FR-9 (plano §4.9): linhas de descrição como estão no arquivo.
        [Test]
        public void RoItemTable_ReadsDescriptions()
        {
            const string lua =
                "tbl = {\n" +
                "\t[1201] = {\n\t\tidentifiedDescriptionName = { \"^0000FFFaca.^000000\", \"\", \"Peso: 40\" },\n" +
                "\t\tunidentifiedDescriptionName = { \"Peso: 40\" }\n\t},\n" +
                "\t[501] = { identifiedDescriptionName = {} }\n" +
                "}";

            Assert.That(RoItemTable.TryRead(lua, "iteminfo_new.lub", out var t, out string reason), Is.True, reason);
            Assert.That(t.TryGet(1201, out var knife), Is.True);
            CollectionAssert.AreEqual(new[] { "^0000FFFaca.^000000", "", "Peso: 40" }, knife.IdentifiedDescription);
            CollectionAssert.AreEqual(new[] { "Peso: 40" }, knife.UnidentifiedDescription);
            Assert.That(ReferenceEquals(knife.IdentifiedDescription[2], knife.UnidentifiedDescription[0]), Is.True, "linhas repetidas são compartilhadas");
            Assert.That(t.TryGet(501, out var potion), Is.True);
            CollectionAssert.IsEmpty(potion.IdentifiedDescription);
            CollectionAssert.IsEmpty(potion.UnidentifiedDescription);
        }

        // SPEC-0026 FR-9 (plano §4.9): o importador grava as cores em rich text, os encaixes e a ilustração.
        // Tabela e imagens sintéticas, numa raiz de saída descartável.
        [Test]
        public void ItemDataImporter_WritesColorsSlotsAndIllustration()
        {
            const string assetPath = RoImportTestRoot.Folder + "/Data/Client/ItemTable.asset";
            string temp = Path.Combine(Path.GetTempPath(), "RoImportTests", Guid.NewGuid().ToString("N"));
            var roots = RoImportTestRoot.Create();
            try
            {
                string data = Path.Combine(temp, "data");
                string system = Path.Combine(temp, "System");
                Directory.CreateDirectory(system);
                string image = Path.Combine(RoFolderSourceTests.FixtureRoot, "texture", "유저인터페이스", "button.bmp");
                foreach (string file in new[] { "item/knife.bmp", "collection/knife.bmp" })
                {
                    string target = Path.Combine(data, "texture", "유저인터페이스", file);
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.Copy(image, target);
                }
                File.WriteAllText(Path.Combine(system, RoItemTable.FileName(RoItemTableLanguage.Portuguese)),
                    "tbl = {\n" +
                    "\t[501] = { identifiedDisplayName = \"Poção\", identifiedResourceName = \"potion\" },\n" +
                    "\t[1201] = { identifiedDisplayName = \"Faca\", identifiedResourceName = \"knife\", slotCount = 3,\n" +
                    "\t\tidentifiedDescriptionName = { \"^0000ffAzul^000000 e <normal>\" }, unidentifiedDescriptionName = { \"^FF0000?\" } }\n" +
                    "}");

                LogAssert.Expect(LogType.Warning, new Regex("1 ícones ausentes"));
                LogAssert.Expect(LogType.Warning, new Regex("1 ilustrações ausentes"));
                var table = RoItemDataImporter.Run(new RoImportOptions
                {
                    Source = new RoFolderSource(data),
                    SystemSource = new RoFolderSource(system),
                    Roots = roots,
                    LedgerFolder = Path.Combine(temp, "ledger"),
                    ItemTableLanguage = RoItemTableLanguage.Portuguese,
                });

                Assert.That(table, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(table), Is.EqualTo(assetPath));
                var potion = table.Records[0];
                var knife = table.Records[1];
                Assert.That(knife.Slots, Is.EqualTo(3));
                CollectionAssert.AreEqual(new[] { "<color=#0000FF>Azul</color> e &lt;normal>" }, knife.Description);
                CollectionAssert.AreEqual(new[] { "<color=#FF0000>?</color>" }, knife.UnidentifiedDescription);
                CollectionAssert.IsEmpty(potion.Description);

                Assert.That(potion.Illustration, Is.EqualTo(-1), "sem a imagem na origem");
                Assert.That(knife.UnidentifiedIllustration, Is.EqualTo(-1), "sem recurso");
                Assert.That(table.Illustrations.Length, Is.EqualTo(1));
                string illustration = AssetDatabase.GUIDToAssetPath(table.Illustrations[knife.Illustration].AssetGUID);
                Assert.That(illustration, Does.Contain("/collection/knife"));
                Assert.That(AssetDatabase.LoadAssetAtPath<Sprite>(illustration), Is.Not.Null);
            }
            finally
            {
                RoImportTestRoot.Delete();
                if (Directory.Exists(temp)) Directory.Delete(temp, recursive: true);
            }
        }

        [TestCase(RoItemTableLanguage.Portuguese, "iteminfo_new.lub")]
        [TestCase(RoItemTableLanguage.English, "english/iteminfo_new.lub")]
        [TestCase(RoItemTableLanguage.Spanish, "spanish/iteminfo_new.lub")]
        public void EachLanguageHasItsFile(RoItemTableLanguage language, string file)
        {
            Assert.That(RoItemTable.FileName(language), Is.EqualTo(file));
        }

        [Test]
        public void TheTableMustBeNamedTbl()
        {
            Assert.That(RoItemTable.TryRead("itemInfo = {}", "x.lub", out _, out string reason), Is.False);
            Assert.That(reason, Does.Contain("tbl"));
        }

        [Test, Category(CatalogTestFiles.Category)]
        public void ReadsThePortugueseTable()
        {
            string lua = CatalogTestFiles.SystemLua(RoItemTable.FileName(RoItemTableLanguage.Portuguese), RoLubEncoding.Utf8);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            long before = GC.GetTotalMemory(true);
            var watch = Stopwatch.StartNew();
            Assert.That(RoItemTable.TryRead(lua, "iteminfo_new.lub", out var t, out string reason), Is.True, reason);
            watch.Stop();
            long after = GC.GetTotalMemory(true);

            Assert.That(t.Count, Is.EqualTo(17482));
            Assert.That(t.TryGet(501, out var potion) ? potion.IdentifiedResource : null, Is.EqualTo("빨간포션"));
            Assert.That(t.TryGet(1201, out var knife) ? knife.ClassNum : -1, Is.EqualTo(1));
            Assert.That(t.TryGet(2220, out var hat) ? hat.ClassNum : -1, Is.EqualTo(16));
            TestContext.WriteLine($"Portuguese: {t.Count} items, parse {watch.ElapsedMilliseconds} ms, retained {(after - before) / 1024} KB");
            GC.KeepAlive(t);
        }

        [Test, Category(CatalogTestFiles.Category)]
        public void ReadsTheEnglishTable()
        {
            string lua = CatalogTestFiles.SystemLua(RoItemTable.FileName(RoItemTableLanguage.English), RoLubEncoding.Utf8);
            Assert.That(RoItemTable.TryRead(lua, "english/iteminfo_new.lub", out var t, out string reason), Is.True, reason);
            Assert.That(t.Count, Is.EqualTo(17906));
            Assert.That(t.TryGet(501, out var potion) ? potion.IdentifiedResource : null, Is.EqualTo("빨간포션"));
        }
    }
}
