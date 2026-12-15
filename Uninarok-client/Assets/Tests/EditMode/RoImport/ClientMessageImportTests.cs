using System.IO;
using NUnit.Framework;
using UnityEditor;
using Uninarok.ClientData;
using Uninarok.RoImport.Core.Skills;
using Uninarok.RoImport.Editor.Ui;
using Uninarok.RoImport.Tests.Catalog;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Tests
{
    /// <summary>
    /// SPEC-0021 FR-9 e FR-13, plano §6. Precisa dos arquivos do cliente (<c>NeedsData</c>): sem o CSV o teste é ignorado,
    /// nunca falha. Confere os dois ids de mensagem usados pelo jogo no CSV do cliente e no asset gerado pelo importador.
    /// </summary>
    public class ClientMessageImportTests
    {
        // FR-9: item no chão, "Nome : N un".
        const int GroundItemMessageId = 183;
        const string GroundItemMessageText = "%s : %d un";

        // FR-13: aviso de coleta, " - N obtido.".
        const int PickupNoticeMessageId = 696;
        const string PickupNoticeMessageText = " - %d obtido.";

        [Test, Category(CatalogTestFiles.Category)]
        public void ClientMessageImport_KnownIds_183_696()
        {
            string csv = Path.Combine(RoSourceLocation.Resolve(), RoMsgStringTable.FileName);
            if (!File.Exists(csv)) Assert.Ignore("msgstringtable_ml.csv não encontrado: " + csv);

            // O id de mensagem é o índice (base 0) da linha do CSV (FR-9).
            Assert.That(RoMsgStringTable.TryReadAll(csv, new RoSkillDecodeLog(), out var rows), Is.True, "TryReadAll falhou em " + csv);
            Assert.That(rows.Count, Is.GreaterThan(PickupNoticeMessageId));
            Assert.That(rows[GroundItemMessageId].Texts[(int)SkillLanguage.PtBr], Is.EqualTo(GroundItemMessageText));
            Assert.That(rows[PickupNoticeMessageId].Texts[(int)SkillLanguage.PtBr], Is.EqualTo(PickupNoticeMessageText));

            // O asset gerado por RoClientMessageImporter (menu Uninarok/RO Import/Client messages) tem os mesmos textos.
            var table = AssetDatabase.LoadAssetAtPath<ClientMessageTable>(ClientDataKeys.ClientMessages);
            Assert.That(table, Is.Not.Null, "asset ausente; rode o menu Uninarok/RO Import/Client messages");
            Assert.That(table.TryGet(GroundItemMessageId, out string ground), Is.True);
            Assert.That(ground, Is.EqualTo(GroundItemMessageText));
            Assert.That(table.TryGet(PickupNoticeMessageId, out string notice), Is.True);
            Assert.That(notice, Is.EqualTo(PickupNoticeMessageText));
        }

        // SPEC-0022 FR-13, plano §1: 0x627 (MSI_SKILL_FAIL) é a linha de índice 1575 do arquivo.
        [Test, Category(CatalogTestFiles.Category)]
        public void ClientMessageImport_Id0x627_IsLine1575()
        {
            const int skillFailId = 0x627;
            string csv = Path.Combine(RoSourceLocation.Resolve(), RoMsgStringTable.FileName);
            if (!File.Exists(csv)) Assert.Ignore("msgstringtable_ml.csv não encontrado: " + csv);

            Assert.That(RoMsgStringTable.TryReadAll(csv, new RoSkillDecodeLog(), out var rows), Is.True, "TryReadAll falhou em " + csv);
            Assert.That(rows[skillFailId].Key, Is.EqualTo("MSI_SKILL_FAIL"));

            var table = AssetDatabase.LoadAssetAtPath<ClientMessageTable>(ClientDataKeys.ClientMessages);
            Assert.That(table, Is.Not.Null, "asset ausente; rode o menu Uninarok/RO Import/Client messages");
            Assert.That(table.Texts.Length, Is.EqualTo(rows.Count), "toda linha do arquivo conta");
            Assert.That(table.Keys[skillFailId], Is.EqualTo(rows[skillFailId].Key));
            Assert.That(table.TryGet(skillFailId, out string text), Is.True);
            Assert.That(text, Is.EqualTo(rows[skillFailId].Texts[(int)SkillLanguage.PtBr]));
        }
    }
}
