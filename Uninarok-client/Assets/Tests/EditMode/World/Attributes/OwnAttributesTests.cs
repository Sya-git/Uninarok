using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Packets.In.Map;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0027 FR-8 a FR-10 (PLAN-0027 4.3, 6): os atributos próprios e Exibir Equip pela conexão simulada, sem cena.
    // Escritos antes do código (T2.4).
    [Ignore("pending T2.5")]
    public class OwnAttributesTests
    {
        // SP_STR..SP_LUK, SP_USTR..SP_ULUK e SP_STATUSPOINT (PLAN-0027 E4)
        const int SpStr = 13, SpUStr = 32, SpStatusPoint = 9;
        const int Kinds = 6;

        Rig _rig;
        readonly List<string> _warnings = new List<string>();
        readonly List<string> _logs = new List<string>();

        OwnAttributes Attributes => _rig.Session.Attributes;
        OwnStatus Status => _rig.Session.Status;

        [SetUp]
        public void SetUp()
        {
            _rig = new Rig().ToInGame(OwnCharacterTests.Character(null));
            _warnings.Clear();
            _logs.Clear();
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            Assert.AreEqual(0, _rig.Client.HandlerErrors.Count);
            _rig.Dispose();
        }

        void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Warning) _warnings.Add(message);
            if (type == LogType.Log) _logs.Add(message);
        }

        // ---- pacotes (a carga, sem o id) ----

        // Valor do atributo i: 10 + i; custo: 2 + i; valores de combate na ordem do pacote: 100 a 112.
        void Initial(int points)
        {
            string payload = Le16(points);
            for (int i = 0; i < Kinds; i++) payload += $"{10 + i:X2}{2 + i:X2}";
            for (int i = 0; i < 13; i++) payload += Le16(100 + i);
            _rig.Client.Deliver(new STATUS_INITIAL(Hex(payload + Le16(0))));
        }

        void Value(int statusId, int baseValue, int bonus) =>
            _rig.Client.Deliver(new STATUS_VALUE(Hex(Le((uint)statusId) + Le((uint)baseValue) + Le(unchecked((uint)bonus)))));

        void Cost(int statusId, int cost) => _rig.Client.Deliver(new STATUS_COST(Hex(Le16(statusId) + $"{cost:X2}")));

        void UpAck(int statusId, bool ok, int value) =>
            _rig.Client.Deliver(new STATUS_UP_ACK(Hex(Le16(statusId) + (ok ? "01" : "00") + $"{value:X2}")));

        void Notify(bool showEquip) => _rig.Client.Deliver(new CONFIG_NOTIFY(Hex(showEquip ? "01" : "00")));

        void Points(int points) => _rig.Client.Deliver(Parameter(SpStatusPoint, points));

        static byte[] RaiseBytes(int statusId) => Hex("BB00" + Le16(statusId) + "01");
        static byte[] ShowEquipBytes(bool value) => Hex("D802" + Le(0) + Le(value ? 1u : 0u));

        void AssertSent(params byte[][] expected)
        {
            var sent = _rig.Client.Sent;
            Assert.AreEqual(expected.Length, sent.Count, "pacotes enviados");
            for (int i = 0; i < expected.Length; i++) CollectionAssert.AreEqual(expected[i], sent[i].Bytes);
        }

        (int Base, int Bonus, int Cost) Of(AttributeKind kind) => (Attributes.Base(kind), Attributes.Bonus(kind), Attributes.Cost(kind));

        void Disconnect() => _rig.Client.RaiseDisconnected(new CloseInfo(CloseReason.RemoteClosed, "bye"));
        void ChangeMap() => _rig.Client.Deliver(new MAP_CHANGE(new byte[20]));

        // ---- estado pelos pacotes do servidor ----

        [Test]
        public void StatusInitial_StoresValuesCosts_AndCombat()
        {
            int version = Attributes.Version;

            Initial(48);

            Assert.AreNotEqual(version, Attributes.Version);
            for (int i = 0; i < Kinds; i++) Assert.AreEqual((10 + i, 0, 2 + i), Of((AttributeKind)i), $"{(AttributeKind)i}");
            Assert.AreEqual(48, Status.StatusPoints);
            Assert.AreEqual((100, 101, 102, 103), (Status.Atk1, Status.Atk2, Status.Matk1, Status.Matk2));
            Assert.AreEqual((104, 105, 106, 107), (Status.Def1, Status.Def2, Status.Mdef1, Status.Mdef2));
            Assert.AreEqual((108, 109, 110, 111, 112), (Status.Hit, Status.Flee1, Status.Flee2, Status.Critical, Status.Aspd));
        }

        // D10: o valor vem inteiro, mesmo acima de 255.
        [Test]
        public void StatusValue_SetsBaseAndBonus_OfItsAttributeOnly([Values(0, 1, 2, 3, 4, 5)] int kind)
        {
            Initial(0);
            int version = Attributes.Version;

            Value(SpStr + kind, 300, -3);

            Assert.AreNotEqual(version, Attributes.Version);
            for (int i = 0; i < Kinds; i++)
                Assert.AreEqual(i == kind ? (300, -3, 2 + i) : (10 + i, 0, 2 + i), Of((AttributeKind)i), $"{(AttributeKind)i}");
        }

        [TestCase(12)]
        [TestCase(19)]
        public void StatusValue_OfAnotherType_IsIgnored_WithOneLog(int statusId)
        {
            Initial(0);
            int version = Attributes.Version;
            _logs.Clear();

            Value(statusId, 99, 9);

            Assert.AreEqual((version, 1), (Attributes.Version, _logs.Count));
            for (int i = 0; i < Kinds; i++) Assert.AreEqual((10 + i, 0, 2 + i), Of((AttributeKind)i), $"{(AttributeKind)i}");
        }

        [Test]
        public void StatusCost_SetsTheCost_OfItsAttributeOnly([Values(0, 1, 2, 3, 4, 5)] int kind)
        {
            int version = Attributes.Version;

            Cost(SpUStr + kind, 9);

            Assert.AreNotEqual(version, Attributes.Version);
            for (int i = 0; i < Kinds; i++) Assert.AreEqual(i == kind ? 9 : 0, Attributes.Cost((AttributeKind)i), $"{(AttributeKind)i}");
        }

        [TestCase(31)]
        [TestCase(38)]
        public void StatusCost_OfAnotherType_IsIgnored(int statusId)
        {
            int version = Attributes.Version;

            Cost(statusId, 9);

            Assert.AreEqual(version, Attributes.Version);
            for (int i = 0; i < Kinds; i++) Assert.AreEqual(0, Attributes.Cost((AttributeKind)i), $"{(AttributeKind)i}");
        }

        // ---- subir atributo (FR-8) ----

        [Test]
        public void CanRaise_NeedsAKnownCost_AndEnoughPoints()
        {
            Points(3);
            Assert.IsFalse(Attributes.CanRaise(AttributeKind.Str), "sem custo do servidor");

            Cost(SpUStr, 2);
            Assert.IsTrue(Attributes.CanRaise(AttributeKind.Str), "3 pontos, custo 2");
            Cost(SpUStr, 3);
            Assert.IsTrue(Attributes.CanRaise(AttributeKind.Str), "pontos iguais ao custo");
            Cost(SpUStr, 4);
            Assert.IsFalse(Attributes.CanRaise(AttributeKind.Str));

            Cost(SpUStr, 2);
            Points(1);
            Assert.IsFalse(Attributes.CanRaise(AttributeKind.Str));
        }

        [Test]
        public void Raise_SendsStatusUp_AndChangesNothing([Values(0, 1, 2, 3, 4, 5)] int kind)
        {
            var attribute = (AttributeKind)kind;
            Initial(48);
            int version = Attributes.Version, statusVersion = Status.Version;

            Assert.IsTrue(Attributes.Raise(attribute));
            Assert.IsTrue(Attributes.Raise(attribute), "sem debounce: o servidor recusa o que faltar");

            AssertSent(RaiseBytes(SpStr + kind), RaiseBytes(SpStr + kind));
            Assert.AreEqual((10 + kind, 0, 2 + kind), Of(attribute));
            Assert.AreEqual((version, statusVersion, 48), (Attributes.Version, Status.Version, Status.StatusPoints));
        }

        [Test]
        public void Raise_WithoutEnoughPoints_SendsNothing()
        {
            Assert.IsFalse(Attributes.Raise(AttributeKind.Str), "sem custo");
            Initial(1);

            Assert.IsFalse(Attributes.Raise(AttributeKind.Str));

            AssertSent();
        }

        [Test]
        public void RefusedAck_ChangesNothing_WithOneWarning()
        {
            Initial(48);
            int version = Attributes.Version;
            _warnings.Clear();

            UpAck(SpStr, false, 11);

            Assert.AreEqual(1, _warnings.Count);
            Assert.AreEqual((version, 48), (Attributes.Version, Status.StatusPoints));
            Assert.AreEqual((10, 0, 2), Of(AttributeKind.Str));
        }

        // D10: o valor do ack vem preso a 255; vale o 0x0141.
        [Test]
        public void AcceptedAck_DoesNotChangeTheValue()
        {
            Initial(48);
            int version = Attributes.Version;
            _warnings.Clear();

            UpAck(SpStr, true, 255);

            Assert.AreEqual((version, 0), (Attributes.Version, _warnings.Count));
            Assert.AreEqual((10, 0, 2), Of(AttributeKind.Str));
        }

        // ---- Exibir Equip (FR-10) ----

        [Test]
        public void ShowEquip_StartsFalse_AndFollowsTheNotify()
        {
            Assert.IsFalse(Attributes.ShowEquip);
            int version = Attributes.Version;

            Notify(true);
            Assert.IsTrue(Attributes.ShowEquip);
            Assert.AreNotEqual(version, Attributes.Version);

            version = Attributes.Version;
            Notify(false);
            Assert.IsFalse(Attributes.ShowEquip);
            Assert.AreNotEqual(version, Attributes.Version);
        }

        // D5: o 0x02D8 não tem resposta, então o estado muda ao enviar.
        [Test]
        public void SetShowEquip_SendsTheConfig_AndChangesTheState()
        {
            int version = Attributes.Version;

            Assert.IsTrue(Attributes.SetShowEquip(true));
            Assert.IsTrue(Attributes.ShowEquip);
            Assert.AreNotEqual(version, Attributes.Version);
            Assert.IsTrue(Attributes.SetShowEquip(false));
            Assert.IsFalse(Attributes.ShowEquip);

            AssertSent(ShowEquipBytes(true), ShowEquipBytes(false));
        }

        // ---- fora do jogo, reset e troca de mapa ----

        [Test]
        public void Requests_OutOfGame_SendNothing()
        {
            Initial(48);
            ChangeMap();
            _rig.Client.ClearRecords();

            Assert.IsFalse(Attributes.Raise(AttributeKind.Str));
            Assert.IsFalse(Attributes.SetShowEquip(true));

            Assert.IsFalse(Attributes.ShowEquip);
            AssertSent();
        }

        [Test]
        public void Reset_OnLeavingTheGame_ForgetsEverything()
        {
            Initial(48);
            Value(SpStr, 20, 5);
            Notify(true);
            int version = Attributes.Version;

            Disconnect();

            Assert.AreNotEqual(version, Attributes.Version);
            for (int i = 0; i < Kinds; i++) Assert.AreEqual((0, 0, 0), Of((AttributeKind)i), $"{(AttributeKind)i}");
            Assert.IsFalse(Attributes.ShowEquip);
            Assert.AreEqual(0, Status.StatusPoints);
        }

        // Os pacotes também valem com o mapa carregando.
        [Test]
        public void MapChange_KeepsTheState_AndStillReceives()
        {
            Initial(48);
            Value(SpStr, 20, 5);
            Notify(true);

            ChangeMap();
            Value(SpStr + 1, 30, 1);
            _rig.Session.BeginMap(_rig.Grid);
            _rig.Flow.MapLoaded();

            Assert.AreEqual((20, 5, 2), Of(AttributeKind.Str));
            Assert.AreEqual((30, 1, 3), Of(AttributeKind.Agi));
            Assert.IsTrue(Attributes.ShowEquip);
        }
    }
}
