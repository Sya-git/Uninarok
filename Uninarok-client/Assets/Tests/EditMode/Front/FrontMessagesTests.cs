using NUnit.Framework;
using Uninarok.ClientData;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Managers;
using Unity.Collections;
using UnityEngine;

namespace Uninarok.Front.Tests
{
    // SPEC-0023 FR-4, FR-18; PLAN-0023 4.8. Tabela montada em memória, sem arquivo do cliente.
    public class FrontMessagesTests
    {
        const int TableSize = 2000;
        const int BlockedUntilId = 449;

        ClientMessageTable _table;
        ClientMessageTable _emptyTable;

        [SetUp]
        public void SetUp()
        {
            _table = ScriptableObject.CreateInstance<ClientMessageTable>();
            _table.Keys = new string[TableSize];
            _table.Texts = new string[TableSize];
            for (int id = 0; id < TableSize; id++)
            {
                _table.Keys[id] = "";
                _table.Texts[id] = "msg-" + id;
            }
            _table.Texts[BlockedUntilId] = "msg-449 %s";

            _emptyTable = ScriptableObject.CreateInstance<ClientMessageTable>();
            _emptyTable.Keys = new string[0];
            _emptyTable.Texts = new string[0];
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_table);
            Object.DestroyImmediate(_emptyTable);
        }

        static FlowFailure Refused(ReasonSource source, FailureCode code, int serverCode, string date = "")
        {
            var reason = new ServerReason(source, serverCode, new FixedString64Bytes(date));
            return new FlowFailure(code, "diagnóstico", in reason);
        }

        static FlowFailure Notice(int code) => Refused(ReasonSource.ServerNotice, FailureCode.RemoteClosed, code);

        static FlowFailure Login(int code, string date = "") =>
            Refused(ReasonSource.LoginRefusal, FailureCode.LoginRefused, code, date);

        [Ignore("pending T3.3")]
        [TestCase(0, 3)]
        [TestCase(1, 4)]
        [TestCase(2, 5)]
        [TestCase(3, 241)]
        [TestCase(4, 264)]
        [TestCase(5, 305)]
        [TestCase(8, 441)]
        [TestCase(9, 529)]
        [TestCase(10, 530)]
        [TestCase(15, 579)]
        [TestCase(6, 3)]
        [TestCase(200, 3)]
        public void ForFailure_ServerNotice_UsesClientMessage(int code, int messageId)
        {
            Assert.AreEqual("msg-" + messageId, FrontMessages.ForFailure(Notice(code), _table));
        }

        [Ignore("pending T3.3")]
        [TestCase(0, 6)]
        [TestCase(1, 7)]
        [TestCase(2, 8)]
        [TestCase(3, 3)]
        [TestCase(4, 266)]
        [TestCase(5, 310)]
        [TestCase(7, 9)]
        [TestCase(200, 9)]
        public void ForFailure_LoginRefusal_UsesClientMessage(int code, int messageId)
        {
            Assert.AreEqual("msg-" + messageId, FrontMessages.ForFailure(Login(code), _table));
        }

        [Test, Ignore("pending T3.3")]
        public void ForFailure_BlockedUntilDate_ShowsTheDate()
        {
            string text = FrontMessages.ForFailure(Login(6, "2027-01-31 12:00:00"), _table);

            Assert.AreEqual("msg-449 2027-01-31 12:00:00", text);
        }

        [Test, Ignore("pending T3.3")]
        public void ForFailure_ConnectionFailures_UseConnectionMessages()
        {
            foreach (FailureCode code in new[] { FailureCode.ConnectFailed, FailureCode.ConnectTimeout })
            {
                string text = FrontMessages.ForFailure(new FlowFailure(code, null), _table);

                Assert.That(text, Is.EqualTo("msg-1").Or.EqualTo("msg-2"), code.ToString());
            }
        }

        [Test, Ignore("pending T3.3")]
        public void ForFailure_DroppedConnection_UsesDropMessage()
        {
            string text = FrontMessages.ForFailure(new FlowFailure(FailureCode.RemoteClosed, null), _table);

            Assert.AreEqual("msg-3", text);
        }

        // Id ausente na tabela: texto pt-BR fixo, nunca vazio.
        [Test, Ignore("pending T3.3")]
        public void ForFailure_EmptyTable_HasFixedTextForEveryReason()
        {
            foreach (FailureCode code in (FailureCode[])System.Enum.GetValues(typeof(FailureCode)))
            {
                string text = FrontMessages.ForFailure(new FlowFailure(code, null), _emptyTable);

                Assert.IsNotEmpty(text, code.ToString());
            }

            Assert.IsNotEmpty(FrontMessages.ForFailure(Notice(2), _emptyTable));
            Assert.IsNotEmpty(FrontMessages.ForFailure(Login(1), _emptyTable));
            Assert.IsNotEmpty(FrontMessages.ForFailure(
                Refused(ReasonSource.CharacterRefusal, FailureCode.LoginRefused, 0), _emptyTable));
        }

        // Motivos diferentes mostram avisos diferentes, mesmo sem a tabela.
        [Test, Ignore("pending T3.3")]
        public void ForFailure_EmptyTable_DistinguishesLoginReasons()
        {
            string unknownAccount = FrontMessages.ForFailure(Login(0), _emptyTable);
            string wrongPassword = FrontMessages.ForFailure(Login(1), _emptyTable);

            Assert.AreNotEqual(unknownAccount, wrongPassword);
        }

        [Ignore("pending T3.3")]
        [TestCase((byte)0x00, 10)]
        [TestCase((byte)0xFF, 11)]
        public void ForCreation_UsesClientMessage(byte code, int messageId)
        {
            Assert.AreEqual("msg-" + messageId, FrontMessages.ForCreation(code, _table));
        }

        [Ignore("pending T3.3")]
        [TestCase((byte)0x00)]
        [TestCase((byte)0x01)]
        [TestCase((byte)0x02)]
        [TestCase((byte)0x03)]
        [TestCase((byte)0xFF)]
        public void ForCreation_EmptyTable_HasFixedText(byte code)
        {
            Assert.IsNotEmpty(FrontMessages.ForCreation(code, _emptyTable));
        }

        [Ignore("pending T3.3")]
        [TestCase(CharacterRequest.Delete)]
        [TestCase(CharacterRequest.CancelDelete)]
        [TestCase(CharacterRequest.ConfirmDelete)]
        public void ForDelete_EmptyTable_HasFixedTextForRefusals(CharacterRequest request)
        {
            foreach (int result in new[] { 0, 2, 3, 4, 5, 200 })
            {
                Assert.IsNotEmpty(FrontMessages.ForDelete(request, result, _emptyTable), "result " + result);
            }
        }

        [Ignore("pending T3.3")]
        [TestCase(PinError.Wrong)]
        [TestCase(PinError.Weak)]
        [TestCase(PinError.Duplicated)]
        [TestCase(PinError.PersonalNumber)]
        [TestCase(PinError.Failed)]
        public void ForPin_EmptyTable_HasFixedText(PinError error)
        {
            Assert.IsNotEmpty(FrontMessages.ForPin(error, _emptyTable));
        }
    }
}
