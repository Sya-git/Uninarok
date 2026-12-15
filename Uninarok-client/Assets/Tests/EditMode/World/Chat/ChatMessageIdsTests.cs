using NUnit.Framework;
using Uninarok.ClientData;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.World.Chat;
using UnityEngine;
using UnityEngine.TestTools;

namespace Uninarok.World.Tests
{
    // SPEC-0022 FR-13, plano §1: o id das mensagens de tabela é o índice (base 0) da ClientMessageTable.
    public sealed class ChatMessageIdsTests
    {
        const string Overweight = "Você não pode carregar mais itens porque está com peso em excesso.";

        ClientMessageTable _table;

        [SetUp]
        public void SetUp()
        {
            _table = ScriptableObject.CreateInstance<ClientMessageTable>();
            _table.Keys = new string[0x35];
            _table.Texts = new string[0x35];
            _table.Texts[0x34] = Overweight;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_table);

        // Como o ChatBinder vai passar a tabela ao OwnChat.UseTexts (plano §4.2): null quando o id não existe.
        string Message(int id) => _table.TryGet(id, out var text) ? text : null;

        [Test]
        public void TableMessage_ResolvesTheZeroBasedId()
        {
            var packet = new TABLE_MESSAGE(new byte[] { 0x34, 0x00 });
            Assert.AreEqual(Overweight, ChatMessageIds.Text(Message, packet.MessageId));
        }

        [TestCase(99999)]
        [TestCase(1)] // linha vazia
        public void UnknownId_ShowsTheNumberAndOnlyLogs(int id)
        {
            LogAssert.Expect(LogType.Log, $"[Chat] mensagem {id} fora da tabela do cliente.");
            Assert.AreEqual($"[msg {id}]", ChatMessageIds.Text(Message, id));
        }

        [Test]
        public void WithoutTheTable_ShowsTheNumber()
        {
            LogAssert.Expect(LogType.Log, "[Chat] mensagem 52 fora da tabela do cliente.");
            Assert.AreEqual("[msg 52]", ChatMessageIds.Text(null, 0x34));
        }
    }
}
