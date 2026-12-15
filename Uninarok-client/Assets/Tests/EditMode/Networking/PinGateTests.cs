using System;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Collections;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Managers;
using Uninarok.Networking.Packets;

namespace Uninarok.Networking.Tests
{
    // SPEC-0023 FR-7, FR-8 (plan 4.4, 6): portão de PIN, do pedido ao servidor até o bloqueio dos comandos.
    public class PinGateTests
    {
        private FakeNetworkClient _client;
        private FakeClock _clock;
        private NetworkFlow _flow;
        private readonly List<(PinGate, PinError)> _changes = new List<(PinGate, PinError)>();

        [SetUp]
        public void SetUp()
        {
            _client = new FakeNetworkClient();
            _clock = new FakeClock { NowMs = 100_000 };
            _flow = new NetworkFlow(_client, _clock, new NetworkSettings(), new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));
            _changes.Clear();
            _flow.Character.PinGateChanged += (gate, error) => _changes.Add((gate, error));
        }

        [TearDown]
        public void TearDown() => _flow.Dispose();

        private PinGate Gate => _flow.Character.PinGate;

        private void ToCharServer()
        {
            _flow.StartLogin("user", "pass");
            _client.RaiseConnected(ConnectionRole.Login);
            _client.Deliver(TestPackets.AcceptLoginWithOneServer());
            _flow.SelectServer(0);
            _client.RaiseConnected(ConnectionRole.Character);
        }

        private void ReceiveList()
        {
            _client.Deliver(TestPackets.CharacterData(TestPackets.CharBytes(1, "One", 0)));
            _flow.Tick();
        }

        private void ToCharSelection()
        {
            ToCharServer();
            ReceiveList();
        }

        private void ToGate(short state)
        {
            ToCharSelection();
            _client.Deliver(TestPackets.PinLoginState(state));
        }

        private void Advance(double seconds)
        {
            _clock.AdvanceSeconds(seconds);
            _flow.Tick();
        }

        private int Requests => _client.SentCount(PacketIds.PINCODE_WINDOW_REQUEST);

        private byte[] LastSent(ushort id)
        {
            for (int i = _client.Sent.Count - 1; i >= 0; i--)
                if (_client.Sent[i].Id == id) return _client.Sent[i].Bytes;
            Assert.Fail("nada enviado com o id 0x" + id.ToString("X4"));
            return null;
        }

        private static CharacterDraft Draft()
            => new CharacterDraft(new FixedString32Bytes("Hero"), 1, 3, 7, 4001, AccountSex.SEX_MALE);

        // ---- estados (FR-7, FR-8) ----

        [Test]
        public void BeforeTheServerSaysAnything_TheGateIsWaiting()
        {
            ToCharSelection();
            Assert.AreEqual(PinGate.Waiting, Gate);
            Assert.AreEqual(0, _changes.Count);
        }

        [TestCase((short)0, PinGate.Passed)]
        [TestCase((short)1, PinGate.Enter)]
        [TestCase((short)2, PinGate.Create)]
        [TestCase((short)3, PinGate.Change)]
        [TestCase((short)4, PinGate.Create)]        // PINCODE_NEW do rAthena
        [TestCase((short)7, PinGate.Passed)]
        public void LoginState_SetsTheGate(short state, PinGate expected)
        {
            ToCharSelection();
            _client.Deliver(TestPackets.PinLoginState(state, 0x1234));

            Assert.AreEqual(expected, Gate);
            Assert.AreEqual(0x1234u, _flow.Character.PinSeed);
            CollectionAssert.AreEqual(new[] { (expected, PinError.None) }, _changes);
        }

        [TestCase((short)0, PinGate.Passed)]
        [TestCase((short)1, PinGate.Enter)]
        public void LoginState3_SetsTheGate(short state, PinGate expected)
        {
            ToCharSelection();
            _client.Deliver(TestPackets.PinLoginState3(state, 0x1234));

            Assert.AreEqual(expected, Gate);
            Assert.AreEqual(0x1234u, _flow.Character.PinSeed);
            CollectionAssert.AreEqual(new[] { (expected, PinError.None) }, _changes);
        }

        [Test]
        public void WrongPin_KeepsEnter_AndReportsWrong()
        {
            ToGate(1);
            _client.Deliver(TestPackets.PinLoginState3(8, 2, 2));       // o Hercules usa o 0x0AE9 aqui

            Assert.AreEqual(PinGate.Enter, Gate);
            Assert.AreEqual((PinGate.Enter, PinError.Wrong), _changes[_changes.Count - 1]);
        }

        [TestCase((short)1, PinGate.Enter)]
        [TestCase((short)2, PinGate.Create)]
        [TestCase((short)3, PinGate.Change)]
        public void WeakPin_KeepsTheCurrentStep(short step, PinGate gate)
        {
            ToGate(step);
            _client.Deliver(TestPackets.PinLoginState(5));

            Assert.AreEqual(gate, Gate);
            Assert.AreEqual((gate, PinError.Weak), _changes[_changes.Count - 1]);
        }

        [Test]
        public void EveryStatePacket_UpdatesTheSeed()
        {
            ToCharSelection();
            _client.Deliver(TestPackets.PinLoginState(3, 111));
            Assert.AreEqual(111u, _flow.Character.PinSeed);
            _client.Deliver(TestPackets.PinEditState(2, 222));
            Assert.AreEqual(222u, _flow.Character.PinSeed);
            _client.Deliver(TestPackets.PinLoginState3(8, 333));
            Assert.AreEqual(333u, _flow.Character.PinSeed);
        }

        [Test]
        public void PinCreated_ThenAsked_MovesToEnter()
        {
            ToGate(2);
            _client.Deliver(TestPackets.PinMakeState(0));
            _client.Deliver(TestPackets.PinLoginState(1));

            Assert.AreEqual(PinGate.Enter, Gate);
            Assert.AreEqual((PinGate.Enter, PinError.None), _changes[_changes.Count - 1]);
        }

        [TestCase((short)1, PinError.Duplicated)]
        [TestCase((short)2, PinError.Weak)]
        [TestCase((short)3, PinError.PersonalNumber)]
        [TestCase((short)4, PinError.Failed)]
        public void CreationRefused_KeepsCreate_AndReportsTheReason(short state, PinError error)
        {
            ToGate(2);
            _client.Deliver(TestPackets.PinMakeState(state));

            Assert.AreEqual(PinGate.Create, Gate);
            Assert.AreEqual((PinGate.Create, error), _changes[_changes.Count - 1]);
        }

        [TestCase((short)1, PinError.Failed)]
        [TestCase((short)2, PinError.Weak)]
        [TestCase((short)3, PinError.PersonalNumber)]
        public void ChangeRefused_KeepsChange_AndReportsTheReason(short state, PinError error)
        {
            ToGate(3);
            _client.Deliver(TestPackets.PinEditState(state));

            Assert.AreEqual(PinGate.Change, Gate);
            Assert.AreEqual((PinGate.Change, error), _changes[_changes.Count - 1]);
        }

        // ---- graça, 0x08C5 e falta de resposta (FR-7) ----

        [Test]
        public void NoSpontaneousState_AsksOnce_AfterTheGrace()
        {
            ToCharSelection();
            Advance(0.9);
            Assert.AreEqual(0, Requests, "ainda na graça de 1 s");

            Advance(0.2);
            Assert.AreEqual(1, Requests);
            CollectionAssert.AreEqual(new byte[] { 0xC5, 0x08, 0x81, 0x84, 0x1E, 0x00 }, LastSent(PacketIds.PINCODE_WINDOW_REQUEST));

            Advance(1);
            Assert.AreEqual(1, Requests, "não repete");
        }

        [Test]
        public void StateWithinTheGrace_NeverAsks()
        {
            ToCharSelection();
            Advance(0.5);
            _client.Deliver(TestPackets.PinLoginState(1));
            Advance(10);

            Assert.AreEqual(0, Requests, "o Hercules responde sempre \"criar PIN\" ao 0x08C5");
            Assert.AreEqual(PinGate.Enter, Gate);
        }

        [Test]
        public void StateBeforeTheList_NeverAsks()
        {
            ToCharServer();
            _client.Deliver(TestPackets.PinLoginState(1));
            ReceiveList();
            Advance(10);

            Assert.AreEqual(0, Requests);
            Assert.AreEqual(PinGate.Enter, Gate);
        }

        [Test]
        public void NoReplyToTheRequest_Passes_After3Seconds()
        {
            ToCharSelection();
            Advance(1.1);
            Advance(2.9);
            Assert.AreEqual(PinGate.Waiting, Gate);

            Advance(0.2);
            Assert.AreEqual(PinGate.Passed, Gate);
            CollectionAssert.AreEqual(new[] { (PinGate.Passed, PinError.None) }, _changes);
            Assert.AreEqual(FlowState.CharSelection, _flow.State, "a falta de resposta não é falha do fluxo");
        }

        [Test]
        public void ReplyToTheRequest_StopsItsDeadline()
        {
            ToCharSelection();
            Advance(1.1);
            _client.Deliver(TestPackets.PinLoginState(1));
            Advance(10);

            Assert.AreEqual(PinGate.Enter, Gate);
        }

        [Test]
        public void LateState_AfterPassingByTimeout_ReopensThePin()
        {
            ToCharSelection();
            Advance(1.1);
            Advance(3.1);
            _client.Deliver(TestPackets.PinLoginState(1));

            Assert.AreEqual(PinGate.Enter, Gate);
        }

        [TestCase((short)5)]
        [TestCase((short)6)]
        [TestCase((short)-7)]
        public void StateThatDefinesNoStep_NeverStrandsTheGate(short state)
        {
            ToGate(state);
            Assert.AreEqual(PinGate.Waiting, Gate);

            Advance(1.1);
            Assert.AreEqual(1, Requests);
            Advance(3.1);
            Assert.AreEqual(PinGate.Passed, Gate);
        }

        [Test]
        public void WrongOldPin_WhileChanging_KeepsChange()
        {
            ToGate(3);
            _client.Deliver(TestPackets.PinLoginState(8));

            Assert.AreEqual(PinGate.Change, Gate);
            Assert.AreEqual((PinGate.Change, PinError.Wrong), _changes[_changes.Count - 1]);
        }

        // ---- 2 e 4 depois do passo fixado (FR-7, FR-8) ----

        [TestCase((short)1, PinGate.Enter, (short)2)]       // Hercules: 0x08B9 atrasado e depois a resposta ao 0x08C5
        [TestCase((short)1, PinGate.Enter, (short)4)]
        [TestCase((short)3, PinGate.Change, (short)2)]
        [TestCase((short)0, PinGate.Passed, (short)2)]
        public void LateCreateState_KeepsTheFixedStep_AndUpdatesTheSeed(short first, PinGate gate, short late)
        {
            ToCharSelection();
            Advance(1.1);
            _client.Deliver(TestPackets.PinLoginState(first, 111));
            _client.Deliver(TestPackets.PinLoginState(late, 222));

            Assert.AreEqual(gate, Gate);
            Assert.AreEqual(222u, _flow.Character.PinSeed);
            Assert.AreEqual((gate, PinError.None), _changes[_changes.Count - 1]);
        }

        [TestCase((short)2)]
        [TestCase((short)4)]
        public void LateCreateState_AfterPassingByTimeout_StillOpensCreate(short state)
        {
            ToCharSelection();
            Advance(1.1);
            Advance(3.1);
            _client.Deliver(TestPackets.PinLoginState(state));

            Assert.AreEqual(PinGate.Create, Gate);
        }

        [Test]
        public void NewSession_FreesTheStep()
        {
            ToGate(1);
            _flow.ReturnToLogin();
            ToGate(2);

            Assert.AreEqual(PinGate.Create, Gate);
        }

        // ---- envio do PIN (FR-7, FR-8) ----

        [TestCase("")]
        [TestCase("123")]
        [TestCase("01234")]
        [TestCase("12a4")]
        [TestCase("\u0661234")]
        public void SubmitPin_RejectsAnythingButFourPositions(string positions)
        {
            ToGate(1);
            Assert.IsFalse(_flow.SubmitPin(positions.AsSpan()));
            Assert.AreEqual(0, _client.SentCount(PacketIds.PINCODE_CHECK));
        }

        [Test]
        public void SubmitPin_InEnter_SendsThePositions()
        {
            ToGate(1);
            Assert.IsTrue(_flow.SubmitPin("0123".AsSpan()));
            CollectionAssert.AreEqual(new byte[] { 0xB8, 0x08, 0x81, 0x84, 0x1E, 0x00, 0x30, 0x31, 0x32, 0x33 },
                LastSent(PacketIds.PINCODE_CHECK));
        }

        [Test]
        public void CreatePin_InCreate_SendsThePositions()
        {
            ToGate(2);
            Assert.IsTrue(_flow.CreatePin("9876".AsSpan()));
            CollectionAssert.AreEqual(new byte[] { 0xBA, 0x08, 0x81, 0x84, 0x1E, 0x00, 0x39, 0x38, 0x37, 0x36 },
                LastSent(PacketIds.PINCODE_SETNEW));
        }

        [Test]
        public void ChangePin_InChange_SendsOldAndNewPositions()
        {
            ToGate(3);
            Assert.IsTrue(_flow.ChangePin("0123".AsSpan(), "4567".AsSpan()));
            CollectionAssert.AreEqual(
                new byte[] { 0xBE, 0x08, 0x81, 0x84, 0x1E, 0x00, 0x30, 0x31, 0x32, 0x33, 0x34, 0x35, 0x36, 0x37 },
                LastSent(PacketIds.PINCODE_CHANGE));
        }

        [TestCase((short)-1, false, false, false)]     // -1: nenhum estado recebido (Waiting)
        [TestCase((short)0, false, false, false)]
        [TestCase((short)1, true, false, true)]      // a troca voluntária vale no passo de digitar
        [TestCase((short)2, false, true, false)]
        [TestCase((short)3, false, false, true)]
        public void PinCommands_AreAcceptedOnlyInTheirStep(short state, bool submit, bool create, bool change)
        {
            ToCharSelection();
            if (state >= 0) _client.Deliver(TestPackets.PinLoginState(state));
            int sent = _client.Sent.Count;

            if (!submit) Assert.IsFalse(_flow.SubmitPin("0123".AsSpan()));
            if (!create) Assert.IsFalse(_flow.CreatePin("0123".AsSpan()));
            if (!change) Assert.IsFalse(_flow.ChangePin("0123".AsSpan(), "4567".AsSpan()));
            Assert.AreEqual(sent, _client.Sent.Count, "comando fora de hora não envia nada");

            if (submit) Assert.IsTrue(_flow.SubmitPin("0123".AsSpan()));
            if (create) Assert.IsTrue(_flow.CreatePin("0123".AsSpan()));
            if (change) Assert.IsTrue(_flow.ChangePin("0123".AsSpan(), "4567".AsSpan()));
        }

        [Test]
        public void PinCommands_OutsideCharSelection_ReturnFalse()
        {
            Assert.IsFalse(_flow.SubmitPin("0123".AsSpan()));
            ToGate(1);
            Assert.IsTrue(_flow.Character.PinGate == PinGate.Enter);
            _client.RaiseDisconnected(new CloseInfo(CloseReason.RemoteClosed, "caiu"), ConnectionRole.Character);

            Assert.IsFalse(_flow.SubmitPin("0123".AsSpan()));
            Assert.AreEqual(0, _client.SentCount(PacketIds.PINCODE_CHECK));
        }

        // ---- bloqueio dos comandos (FR-7) ----

        [TestCase((short)-1)]
        [TestCase((short)1)]
        [TestCase((short)2)]
        [TestCase((short)3)]
        public void SelectAndCreate_AreBlocked_UntilThePinPasses(short state)
        {
            ToCharSelection();
            if (state >= 0) _client.Deliver(TestPackets.PinLoginState(state));

            Assert.IsFalse(_flow.SelectCharacter(0));
            CharacterDraft draft = Draft();
            Assert.IsFalse(_flow.CreateCharacter(in draft));

            Assert.AreEqual(FlowState.CharSelection, _flow.State);
            Assert.AreEqual(0, _client.SentCount(PacketIds.SELECT_CHARACTER));
            Assert.AreEqual(0, _client.SentCount(PacketIds.CREATE_CHARACTER));
        }

        [Test]
        public void SelectCharacter_IsAccepted_OnceThePinPasses()
        {
            ToGate(1);
            _client.Deliver(TestPackets.PinLoginState(0));

            Assert.IsTrue(_flow.SelectCharacter(0));
            Assert.AreEqual(1, _client.SentCount(PacketIds.SELECT_CHARACTER));
        }

        [Test]
        public void CreateCharacter_IsAccepted_OnceThePinPasses()
        {
            ToGate(0);
            CharacterDraft draft = Draft();

            Assert.IsTrue(_flow.CreateCharacter(in draft));
            Assert.AreEqual(1, _client.SentCount(PacketIds.CREATE_CHARACTER));
        }
    }
}
