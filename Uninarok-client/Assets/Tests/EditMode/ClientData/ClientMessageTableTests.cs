using NUnit.Framework;
using UnityEngine;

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

        [Test, Ignore("pending T0.6")]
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
    }
}
