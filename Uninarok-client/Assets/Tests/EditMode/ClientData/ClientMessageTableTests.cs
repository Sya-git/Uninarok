using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using Uninarok.RoImport.Core.Skills;
using Uninarok.SkillData;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Uninarok.ClientData.Tests
{
    // SPEC-0021 FR-9, FR-14, plano §4.1: tabela montada em memória, sem arquivo do cliente.
    public sealed class ClientMessageTableTests
    {
        ClientMessageTable table;

        [SetUp]
        public void SetUp()
        {
            // Como no asset gerado, as linhas sem mensagem ficam vazias (chaves vazias repetidas).
            table = ScriptableObject.CreateInstance<ClientMessageTable>();
            table.Keys = new string[697];
            table.Texts = new string[697];
            for (int i = 0; i < table.Keys.Length; i++)
            {
                table.Keys[i] = "";
                table.Texts[i] = "";
            }
            table.Keys[2] = "MSI_EA2";
            table.Texts[2] = "Texto por chave";
            table.Keys[183] = "MSI_TESTE_183";
            table.Texts[183] = "%s : %d un";
            table.Keys[696] = "MSI_TESTE_696";
            table.Texts[696] = " - %d obtido.";
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(table);

        [Test]
        public void ClientMessageTable_TryGet_ByIdAndKey()
        {
            Assert.IsTrue(table.TryGet(183, out string text));
            Assert.AreEqual("%s : %d un", text);
            Assert.IsTrue(table.TryGet(696, out text), "último id");
            Assert.AreEqual(" - %d obtido.", text);

            Assert.IsFalse(table.TryGet(-1, out _), "id negativo");
            Assert.IsFalse(table.TryGet(697, out _), "id depois do fim");
            Assert.IsFalse(table.TryGet(1, out _), "texto vazio");

            Assert.IsTrue(table.TryGetByKey("MSI_EA2", out text));
            Assert.AreEqual("Texto por chave", text);
            Assert.IsFalse(table.TryGetByKey("MSI_NAO_EXISTE", out _), "chave desconhecida");
        }

        // SPEC-0022 FR-13, plano §1: o id do servidor é o índice (base 0) da linha do CSV, e linha vazia no meio
        // também conta. CSV sintético lido pelo mesmo leitor do importador.
        [Test]
        public void ClientMessageTable_EmptyLineInMiddle_KeepsFollowingIds()
        {
            const int skillFailId = 0x627;
            var lines = new string[skillFailId + 2];
            for (int id = 0; id < lines.Length; id++) lines[id] = CsvLine("linha " + id);
            lines[100] = "";
            lines[skillFailId - 1] = "";

            string path = Path.Combine(Path.GetTempPath(), "msgstringtable_" + Guid.NewGuid().ToString("N") + ".csv");
            File.WriteAllText(path, string.Join("\r\n", lines) + "\r\n", new UTF8Encoding(false));
            try
            {
                Assert.IsTrue(RoMsgStringTable.TryReadAll(path, new RoSkillDecodeLog(), out var rows));
                table.Keys = new string[rows.Count];
                table.Texts = new string[rows.Count];
                for (int id = 0; id < rows.Count; id++)
                {
                    table.Keys[id] = rows[id].Key;
                    table.Texts[id] = rows[id].Texts[(int)SkillLanguage.PtBr];
                }
            }
            finally
            {
                File.Delete(path);
            }

            Assert.AreEqual(lines.Length, table.Texts.Length, "toda linha conta");
            Assert.IsFalse(table.TryGet(100, out _), "linha vazia");
            Assert.IsTrue(table.TryGet(101, out string text), "linha depois da vazia");
            Assert.AreEqual("linha 101", text);
            Assert.IsTrue(table.TryGet(skillFailId, out text));
            Assert.AreEqual("linha 1575", text);
        }

        // Coluna 0 é a chave e a 7 o texto pt, ambas em base64 de UTF-8.
        static string CsvLine(string pt)
        {
            string cell = Convert.ToBase64String(Encoding.UTF8.GetBytes(pt));
            return cell + ",,,,,,," + cell + ",,";
        }
    }
}
