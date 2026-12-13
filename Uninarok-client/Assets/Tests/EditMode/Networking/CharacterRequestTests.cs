using System;
using System.Collections.Generic;
using NUnit.Framework;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Managers;
using Uninarok.Networking.Packets;

namespace Uninarok.Networking.Tests
{
    // SPEC-0023 FR-9, FR-12, FR-15, FR-16 (plan 4.5, 6): respostas da seleção (lista, exclusão, troca) e os comandos com prazo.
    public class CharacterRequestTests
    {
        private const long UnixNow = 1_800_000_000L;
        private const long ClockStart = 100_000;

        private FakeNetworkClient _client;
        private FakeClock _clock;
        private SessionContext _ctx;
        private CharacterManager _manager;       // casos que só tratam pacotes do servidor
        private NetworkFlow _flow;               // casos de comando
        private int _changed;
        private readonly List<(CharacterRequest, int)> _finished = new List<(CharacterRequest, int)>();

        [SetUp]
        public void SetUp()
        {
            _client = new FakeNetworkClient();
            _clock = new FakeClock { NowMs = ClockStart };
            _ctx = null;
            _manager = null;
            _flow = null;
            _changed = 0;
            _finished.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            _manager?.Exit();
            _flow?.Dispose();
        }

        private void Listen(CharacterManager manager)
        {
            manager.CharactersChanged += () => _changed++;
            manager.RequestFinished += (request, result) => _finished.Add((request, result));
        }

        private void UseManager()
        {
            _ctx = new SessionContext { AccountId = 2000001 };
            _manager = new CharacterManager(_client, _ctx, new NetworkSettings(), _clock, () => UnixNow);
            Listen(_manager);
            _manager.Enter();
        }

        // Seleção com dois personagens: CharId 1 no slot 0 e CharId 2 no slot 1.
        private void ReceiveTwoCharacters(int deleteDateOfTwo = 0)
            => _client.Deliver(TestPackets.CharacterData(
                TestPackets.CharBytes(1, "One", 0), TestPackets.CharBytes(2, "Two", 1, deleteDateOfTwo)));

        private void UseFlow()
        {
            _flow = new NetworkFlow(_client, _clock, new NetworkSettings(), new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));
            _ctx = _flow.Context;
            Listen(_flow.Character);
        }

        private void ToCharSelection()
        {
            if (_flow == null) UseFlow();
            _flow.StartLogin("user", "pass");
            _client.RaiseConnected(ConnectionRole.Login);
            _client.Deliver(TestPackets.AcceptLoginWithOneServer());
            _flow.SelectServer(0);
            _client.RaiseConnected(ConnectionRole.Character);
            ReceiveTwoCharacters();
            _flow.Tick();
        }

        private void ToPassedSelection()
        {
            ToCharSelection();
            _client.Deliver(TestPackets.PinLoginState(0));
        }

        private bool Send(CharacterRequest request)
        {
            switch (request)
            {
                case CharacterRequest.Delete: return _flow.DeleteCharacter(2);
                case CharacterRequest.CancelDelete: return _flow.CancelDelete(2);
                case CharacterRequest.ConfirmDelete: return _flow.ConfirmDelete(2, "991231".AsSpan());
                case CharacterRequest.Move: return _flow.MoveCharacter(0, 5);
                default: throw new ArgumentOutOfRangeException(nameof(request));
            }
        }

        private int[] CharIds()
        {
            var ids = new int[_ctx.Characters.Count];
            for (int i = 0; i < ids.Length; i++) ids[i] = _ctx.Characters[i].CharId;
            return ids;
        }

        private byte[] LastSent(ushort id)
        {
            for (int i = _client.Sent.Count - 1; i >= 0; i--)
                if (_client.Sent[i].Id == id) return _client.Sent[i].Bytes;
            Assert.Fail("nada enviado com o id 0x" + id.ToString("X4"));
            return null;
        }

        // ---- lista paginada (FR-9) ----

        [Test]
        public void CharacterPage_UpsertsByCharId()
        {
            UseManager();
            ReceiveTwoCharacters();
            _client.Deliver(TestPackets.CharacterPage(TestPackets.CharBytes(2, "Two", 7), TestPackets.CharBytes(3, "Three", 2)));

            CollectionAssert.AreEquivalent(new[] { 1, 2, 3 }, CharIds());
            Assert.AreEqual(7, _ctx.Characters.Find(c => c.CharId == 2).Slot);
            Assert.Greater(_changed, 0);
        }

        [Test]
        public void EmptyCharacterPage_RemovesNothing()
        {
            UseManager();
            ReceiveTwoCharacters();
            _client.Deliver(TestPackets.CharacterPage());

            CollectionAssert.AreEquivalent(new[] { 1, 2 }, CharIds());
        }

        // ---- respostas de exclusão e troca (FR-12, FR-15, FR-16) ----

        [Test]
        public void DeleteAccepted_WithSuccess_RemovesTheCharacter_AndItsDeadline()
        {
            UseManager();
            ReceiveTwoCharacters();
            _client.Deliver(TestPackets.DeleteReserved(2, 1, 60));
            _changed = 0;
            _finished.Clear();

            _client.Deliver(TestPackets.DeleteAccepted(2, 1));

            CollectionAssert.AreEqual(new[] { 1 }, CharIds());
            Assert.IsFalse(_ctx.DeleteDeadlines.ContainsKey(2));
            Assert.Greater(_changed, 0);
            CollectionAssert.AreEqual(new[] { (CharacterRequest.ConfirmDelete, 1) }, _finished);
        }

        [TestCase(4)]
        [TestCase(5)]
        public void DeleteAccepted_WithFailure_KeepsTheCharacter(int result)
        {
            UseManager();
            ReceiveTwoCharacters();
            _client.Deliver(TestPackets.DeleteAccepted(2, result));

            CollectionAssert.AreEquivalent(new[] { 1, 2 }, CharIds());
            CollectionAssert.AreEqual(new[] { (CharacterRequest.ConfirmDelete, result) }, _finished);
        }

        [Test]
        public void PageSentBeforeTheDeleteAck_LeavesTheCharacterDeleted()
        {
            // O Hercules manda a página (sem o excluído) antes do 0x082A de sucesso.
            UseManager();
            ReceiveTwoCharacters();
            _client.Deliver(TestPackets.CharacterPage(TestPackets.CharBytes(1, "One", 0)));
            _client.Deliver(TestPackets.DeleteAccepted(2, 1));

            CollectionAssert.AreEqual(new[] { 1 }, CharIds());
        }

        [Test]
        public void DeleteReserved_WithSuccess_SetsTheDeadline_FromTheRemainingSeconds()
        {
            UseManager();
            ReceiveTwoCharacters();
            _client.Deliver(TestPackets.DeleteReserved(2, 1, 86400));

            Assert.AreEqual(ClockStart + 86_400_000L, _ctx.DeleteDeadlines[2]);
            CollectionAssert.AreEqual(new[] { (CharacterRequest.Delete, 1) }, _finished);
        }

        [Test]
        public void DeleteReserved_WithFailure_SetsNoDeadline()
        {
            UseManager();
            ReceiveTwoCharacters();
            // Na falha o Hercules manda 0 - time(NULL): o valor não vale nada.
            _client.Deliver(TestPackets.DeleteReserved(2, 4, (int)-UnixNow));

            Assert.IsFalse(_ctx.DeleteDeadlines.ContainsKey(2));
            CollectionAssert.AreEqual(new[] { (CharacterRequest.Delete, 4) }, _finished);
        }

        [TestCase(1, false)]
        [TestCase(2, true)]
        public void DeleteCancelled_ClearsTheDeadline_OnlyOnSuccess(int result, bool kept)
        {
            UseManager();
            ReceiveTwoCharacters();
            _client.Deliver(TestPackets.DeleteReserved(2, 1, 60));
            _finished.Clear();

            _client.Deliver(TestPackets.DeleteCancelled(2, result));

            Assert.AreEqual(kept, _ctx.DeleteDeadlines.ContainsKey(2));
            CollectionAssert.AreEqual(new[] { (CharacterRequest.CancelDelete, result) }, _finished);
        }

        [TestCase((short)0)]
        [TestCase((short)1)]
        public void SlotMoved_ReportsTheResult(short result)
        {
            UseManager();
            ReceiveTwoCharacters();
            _client.Deliver(TestPackets.SlotMoved(result));

            CollectionAssert.AreEqual(new[] { (CharacterRequest.Move, (int)result) }, _finished);
        }

        // ---- data de exclusão da lista (FR-15) ----

        [TestCase((int)UnixNow + 3600, 3_600_000L)]     // timestamp absoluto (Hercules)
        [TestCase(600, 600_000L)]                       // segundos restantes (rAthena)
        public void ListDeleteDate_BecomesALocalDeadline(int deleteDate, long remainingMs)
        {
            UseManager();
            ReceiveTwoCharacters(deleteDate);

            Assert.AreEqual(ClockStart + remainingMs, _ctx.DeleteDeadlines[2]);
            Assert.IsFalse(_ctx.DeleteDeadlines.ContainsKey(1), "sem data, sem prazo");
        }

        [Test]
        public void ListDeleteDate_InThePast_IsAnExpiredDeadline()
        {
            UseManager();
            ReceiveTwoCharacters((int)UnixNow - 3600);

            Assert.LessOrEqual(_ctx.DeleteDeadlines[2], _clock.NowMs);
        }

        [Test]
        public void PageDeleteDate_BecomesALocalDeadline()
        {
            UseManager();
            _client.Deliver(TestPackets.CharacterPage(TestPackets.CharBytes(2, "Two", 1, (int)UnixNow + 60)));

            Assert.AreEqual(ClockStart + 60_000L, _ctx.DeleteDeadlines[2]);
        }

        [Test]
        public void ContextReset_ForgetsTheDeadlines()
        {
            UseManager();
            ReceiveTwoCharacters(600);
            Assert.AreEqual(1, _ctx.DeleteDeadlines.Count);

            _ctx.Reset();

            Assert.AreEqual(0, _ctx.DeleteDeadlines.Count);
        }

        // ---- comandos (FR-12, FR-15, FR-16) ----

        [Test]
        public void DeleteCharacter_SendsTheRequest_AndIsPendingUntilTheReply()
        {
            ToPassedSelection();

            Assert.IsTrue(_flow.DeleteCharacter(2));
            CollectionAssert.AreEqual(new byte[] { 0x27, 0x08, 0x02, 0x00, 0x00, 0x00 }, LastSent(PacketIds.CHARACTER_DELETE_RESERVE));
            Assert.AreEqual(CharacterRequest.Delete, _flow.Character.Pending);
            Assert.AreEqual(FlowState.CharSelection, _flow.State, "a operação não cria estado de fluxo");

            _client.Deliver(TestPackets.DeleteReserved(2, 1, 60));

            Assert.AreEqual(CharacterRequest.None, _flow.Character.Pending);
            CollectionAssert.AreEqual(new[] { (CharacterRequest.Delete, 1) }, _finished);
        }

        [Test]
        public void CancelDelete_SendsTheRequest_AndIsPendingUntilTheReply()
        {
            ToPassedSelection();

            Assert.IsTrue(_flow.CancelDelete(2));
            CollectionAssert.AreEqual(new byte[] { 0x2B, 0x08, 0x02, 0x00, 0x00, 0x00 }, LastSent(PacketIds.CHARACTER_DELETE_CANCEL));
            Assert.AreEqual(CharacterRequest.CancelDelete, _flow.Character.Pending);

            _client.Deliver(TestPackets.DeleteCancelled(2, 1));

            Assert.AreEqual(CharacterRequest.None, _flow.Character.Pending);
        }

        [Test]
        public void ConfirmDelete_SendsTheBirthDate_AndIsPendingUntilTheReply()
        {
            ToPassedSelection();

            Assert.IsTrue(_flow.ConfirmDelete(2, "991231".AsSpan()));
            CollectionAssert.AreEqual(new byte[] { 0x29, 0x08, 0x02, 0x00, 0x00, 0x00, 0x39, 0x39, 0x31, 0x32, 0x33, 0x31 },
                LastSent(PacketIds.CHARACTER_DELETE_ACCEPT));
            Assert.AreEqual(CharacterRequest.ConfirmDelete, _flow.Character.Pending);

            _client.Deliver(TestPackets.CharacterPage(TestPackets.CharBytes(1, "One", 0)));
            Assert.AreEqual(CharacterRequest.ConfirmDelete, _flow.Character.Pending, "a página não é a resposta");
            _client.Deliver(TestPackets.DeleteAccepted(2, 1));

            Assert.AreEqual(CharacterRequest.None, _flow.Character.Pending);
            CollectionAssert.AreEqual(new[] { 1 }, CharIds());
        }

        [Test]
        public void MoveCharacter_SendsBothSlots_AndIsPendingUntilTheReply()
        {
            ToPassedSelection();

            Assert.IsTrue(_flow.MoveCharacter(0, 5));
            CollectionAssert.AreEqual(new byte[] { 0xD4, 0x08, 0x00, 0x00, 0x05, 0x00, 0x00, 0x00 },
                LastSent(PacketIds.CHARACTER_SLOT_MOVE));
            Assert.AreEqual(CharacterRequest.Move, _flow.Character.Pending);

            _client.Deliver(TestPackets.SlotMoved(0));

            Assert.AreEqual(CharacterRequest.None, _flow.Character.Pending);
        }

        [Test]
        public void RefusedRequest_ClearsPending_AndAllowsAnother()
        {
            ToPassedSelection();
            _flow.DeleteCharacter(2);

            _client.Deliver(TestPackets.DeleteReserved(2, 5, 0));

            Assert.AreEqual(CharacterRequest.None, _flow.Character.Pending);
            Assert.IsTrue(_flow.MoveCharacter(0, 5));
        }

        [TestCase(CharacterRequest.Delete)]
        [TestCase(CharacterRequest.CancelDelete)]
        [TestCase(CharacterRequest.ConfirmDelete)]
        [TestCase(CharacterRequest.Move)]
        public void WhileOneIsPending_AnotherIsRejected(CharacterRequest second)
        {
            ToPassedSelection();
            Assert.IsTrue(_flow.DeleteCharacter(1));
            int sent = _client.Sent.Count;

            Assert.IsFalse(Send(second));

            Assert.AreEqual(sent, _client.Sent.Count);
            Assert.AreEqual(CharacterRequest.Delete, _flow.Character.Pending);
        }

        [Test]
        public void WhileOneIsPending_SelectAndCreateAreRejected()
        {
            ToPassedSelection();
            Assert.IsTrue(_flow.DeleteCharacter(2));
            int sent = _client.Sent.Count;

            Assert.IsFalse(_flow.SelectCharacter(0));
            Assert.IsFalse(_flow.CreateCharacter(default));

            Assert.AreEqual(sent, _client.Sent.Count);
            Assert.AreEqual(FlowState.CharSelection, _flow.State);
        }

        [TestCase("")]
        [TestCase("99123")]
        [TestCase("9912310")]
        [TestCase("99123a")]
        public void ConfirmDelete_WithAnInvalidBirthDate_SendsNothing(string birthDate)
        {
            ToPassedSelection();
            int sent = _client.Sent.Count;

            Assert.IsFalse(_flow.ConfirmDelete(2, birthDate.AsSpan()));

            Assert.AreEqual(sent, _client.Sent.Count);
            Assert.AreEqual(CharacterRequest.None, _flow.Character.Pending);
        }

        [TestCase(CharacterRequest.Delete)]
        [TestCase(CharacterRequest.CancelDelete)]
        [TestCase(CharacterRequest.ConfirmDelete)]
        [TestCase(CharacterRequest.Move)]
        public void Commands_OutsideCharSelection_AreRejected(CharacterRequest request)
        {
            if (_flow == null) UseFlow();
            Assert.IsFalse(Send(request), "Idle");

            ToPassedSelection();
            Assert.IsTrue(_flow.SelectCharacter(0));
            int sent = _client.Sent.Count;

            Assert.IsFalse(Send(request), "SelectingCharacter");
            Assert.AreEqual(sent, _client.Sent.Count);
        }

        [TestCase(CharacterRequest.Delete)]
        [TestCase(CharacterRequest.CancelDelete)]
        [TestCase(CharacterRequest.ConfirmDelete)]
        [TestCase(CharacterRequest.Move)]
        public void Commands_BeforeThePinPasses_AreRejected(CharacterRequest request)
        {
            ToCharSelection();
            _client.Deliver(TestPackets.PinLoginState(1));
            int sent = _client.Sent.Count;

            Assert.IsFalse(Send(request));

            Assert.AreEqual(sent, _client.Sent.Count);
            Assert.AreEqual(CharacterRequest.None, _flow.Character.Pending);
        }

        [TestCase(CharacterRequest.Delete)]
        [TestCase(CharacterRequest.CancelDelete)]
        [TestCase(CharacterRequest.ConfirmDelete)]
        [TestCase(CharacterRequest.Move)]
        public void NoReply_FailsWithReplyTimeout(CharacterRequest request)
        {
            ToPassedSelection();
            Assert.IsTrue(Send(request));

            _clock.AdvanceSeconds(14.9);
            _flow.Tick();
            Assert.AreEqual(FlowState.CharSelection, _flow.State);
            Assert.AreEqual(request, _flow.Character.Pending);

            _clock.AdvanceSeconds(0.2);
            _flow.Tick();
            Assert.AreEqual(FlowState.Failed, _flow.State);
            Assert.AreEqual(FailureCode.ReplyTimeout, _flow.Failure.Value.Code);
        }

        [Test]
        public void Reply_EndsTheDeadline()
        {
            ToPassedSelection();
            _flow.DeleteCharacter(2);
            _client.Deliver(TestPackets.DeleteReserved(2, 1, 60));

            _clock.AdvanceSeconds(3600);
            _flow.Tick();

            Assert.AreEqual(FlowState.CharSelection, _flow.State);
        }
    }
}
