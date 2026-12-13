using System.IO;
using NUnit.Framework;
using UnityEditor;
using Uninarok.ClientData;
using Uninarok.RoImport.Core.Catalog.Tables;
using Uninarok.RoImport.Editor.Ui;
using Uninarok.RoImport.Tests.Catalog;

namespace Uninarok.RoImport.Tests
{
    /// <summary>
    /// SPEC-0021 FR-7, plano §4.2. Precisa dos arquivos do cliente (<c>NeedsData</c>): sem a <c>titletable_ptbr.lub</c>
    /// o teste é ignorado, nunca falha. Confere títulos conhecidos no asset <see cref="ClientTitleTable"/> gerado pelo
    /// importador de títulos. Não roda o importador: ele regrava o asset.
    /// </summary>
    public class ClientTitleImportTests
    {
        // Títulos do cliente (FR-7). "Pé-Quente" confere os acentos Cp1252.
        const int YoungTitleId = 1000;
        const string YoungTitle = "Jovem";
        const int HotFootTitleId = 1013;
        const string HotFootTitle = "Pé-Quente";

        // Id ausente no cliente: o asset não pode inventar um título.
        const int AbsentTitleId = 1035;

        [Test, Category(CatalogTestFiles.Category)]
        public void TitleImport_ReadsTable()
        {
            // O arquivo do cliente só serve para decidir se o teste roda; os bytes não são lidos aqui.
            string lub = Path.Combine(RoSourceLocation.Resolve(), RoCatalogTables.TablesFolder + "datainfo/titletable_ptbr.lub");
            if (!File.Exists(lub)) Assert.Ignore("titletable_ptbr.lub não encontrado: " + lub);

            // O asset gerado por RoClientTitleImporter (menu Uninarok/RO Import/Client titles) é o que o jogo carrega.
            var table = AssetDatabase.LoadAssetAtPath<ClientTitleTable>(ClientDataKeys.ClientTitles);
            Assert.That(table, Is.Not.Null, "asset ausente; rode o menu Uninarok/RO Import/Client titles");

            Assert.That(table.TryGet(YoungTitleId, out string young), Is.True, "título 1000 ausente no asset");
            Assert.That(young, Is.EqualTo(YoungTitle));
            Assert.That(table.TryGet(HotFootTitleId, out string hotFoot), Is.True, "título 1013 ausente no asset");
            Assert.That(hotFoot, Is.EqualTo(HotFootTitle));
            Assert.That(table.TryGet(AbsentTitleId, out _), Is.False, "título 1035 não deveria existir");
        }
    }
}
