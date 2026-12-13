using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Uninarok.Networking.Client;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Tests;
using static Uninarok.World.Tests.WorldSessionTests;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Uninarok.World.Tests
{
    // SPEC-0021 FR-7, FR-8, FR-10 (PLAN-0021 4.6): o cache de nomes, com a conexão simulada e o relógio controlado.
    public class UnitNamesTests
    {
        const uint Player = 2000003, Npc = 110000001, NotInView = 2000009, Other = 2000002;

        Rig _rig;
        UnitNames _names;

        [SetUp]
        public void SetUp()
        {
            _rig = new Rig().ToInGame();
            // Instância própria: o teste não depende da ligação em WorldSession.
            _names = new UnitNames(_rig.Session, _rig.Client);
            _names.Register(new Subscriptions(_rig.Client));
        }

        [TearDown]
        public void TearDown() => _rig.Dispose();

        [Test]
        public void UnitNames_Throttle_Push_Generation_Reset()
        {
            Appear(Player);
            _rig.Client.Deliver(Stand(Npc, 102, 100, type: 6, job: 45));

            // No máximo um pedido por segundo por id; sem resposta não há nome
            _names.Request(Player);
            Assert.AreEqual(1, Requests);
            CollectionAssert.AreEqual(Hex("6803" + Le(Player)), _rig.Client.Sent[_rig.Client.Sent.Count - 1].Bytes);
            Assert.IsFalse(_names.TryGet(Player, out _));
            _names.Request(Player);
            _rig.Local.AdvanceMs(999);
            _names.Request(Player);
            Assert.AreEqual(1, Requests, "same id within one second");
            _names.Request(Npc);
            Assert.AreEqual(2, Requests, "the limit is per id");
            _rig.Local.AdvanceMs(1);
            _names.Request(Player);
            Assert.AreEqual(3, Requests, "one second later");

            // A resposta entra no cache, que continua visível enquanto outro pedido espera
            _rig.Client.Deliver(PlayerName(Player, "Alice", "Grupo A", "Guilda B", "Cargo C", 1005));
            Assert.IsTrue(_names.TryGet(Player, out var name));
            Assert.AreEqual("Alice", name.Name);
            Assert.AreEqual("Grupo A", name.Party);
            Assert.AreEqual("Guilda B", name.Guild);
            Assert.AreEqual("Cargo C", name.Position);
            Assert.AreEqual(1005, name.TitleId);
            _rig.Local.AdvanceMs(1000);
            _names.Request(Player);
            Assert.AreEqual(4, Requests);
            Assert.IsTrue(_names.TryGet(Player, out name));
            Assert.AreEqual("Alice", name.Name);

            // Envio do servidor, sem pedido: atualiza o cache e a versão
            int version = name.Version;
            _rig.Client.Deliver(PlayerName(Player, "Alice", "Grupo Z", "Guilda B", "Cargo C", 1005));
            Assert.IsTrue(_names.TryGet(Player, out name));
            Assert.AreEqual("Grupo Z", name.Party);
            Assert.AreNotEqual(version, name.Version);
            _rig.Client.Deliver(NpcName(Npc, "Kafra#prt"));
            Assert.IsTrue(_names.TryGet(Npc, out var npc));
            Assert.AreEqual("Kafra#prt", npc.Name);
            Assert.IsTrue(string.IsNullOrEmpty(npc.Party));
            version = npc.Version;
            _rig.Client.Deliver(NpcName(Npc, "Guardiao"));
            Assert.IsTrue(_names.TryGet(Npc, out npc));
            Assert.AreEqual("Guardiao", npc.Name);
            Assert.AreNotEqual(version, npc.Version);
            _rig.Client.Deliver(PlayerName(NotInView, "Bob", "", "", "", 0));
            Assert.IsFalse(_names.TryGet(NotInView, out _), "a unit that is not in view has no name");

            // Sai e volta: outra geração do slot, o dado antigo nunca aparece
            Assert.IsTrue(_rig.Model.TryGetSlot(Player, out int slot));
            int generation = _rig.Model[slot].Generation;
            _rig.Client.Deliver(VanishPacket(Player, (byte)VanishReason.OutOfSight));
            Assert.IsFalse(_names.TryGet(Player, out _), "gone");
            Appear(Player);
            Assert.IsTrue(_rig.Model.TryGetSlot(Player, out slot));
            Assert.AreNotEqual(generation, _rig.Model[slot].Generation);
            Assert.IsFalse(_names.TryGet(Player, out _), "back with another generation");
            _rig.Local.AdvanceMs(1000);
            _names.Request(Player);
            Assert.AreEqual(5, Requests);
            Assert.IsFalse(_names.TryGet(Player, out _), "still waiting for the answer");
            _rig.Client.Deliver(PlayerName(Player, "Alice", "", "", "", 0));
            Assert.IsTrue(_names.TryGet(Player, out name));
            Assert.AreEqual("Alice", name.Name);
            Assert.IsTrue(string.IsNullOrEmpty(name.Party));
            Assert.IsTrue(string.IsNullOrEmpty(name.Guild));

            // Reset apaga os nomes e o limite de pedidos
            _names.Reset();
            Assert.IsFalse(_names.TryGet(Player, out _));
            Assert.IsFalse(_names.TryGet(Npc, out _));
            _names.Request(Player);
            Assert.AreEqual(6, Requests);
        }

        // Outro jogador: o próprio nunca sai da vista, e estes casos precisam que a unidade saia
        // D13: a geração conta por slot; quem volta em outro slot pode ter o mesmo número
        [Test]
        public void UnitNames_ReturnInAnotherSlot_SameGeneration_NoOldName()
        {
            Appear(Other);
            _rig.Client.Deliver(PlayerName(Other, "Alice", "Grupo A", "", "", 0));
            Assert.IsTrue(_rig.Model.TryGetSlot(Other, out int before));
            int generation = _rig.Model[before].Generation;

            _rig.Client.Deliver(VanishPacket(Other, (byte)VanishReason.OutOfSight));
            Appear(NotInView); // ocupa o slot que ficou livre
            Appear(Other);
            Assert.IsTrue(_rig.Model.TryGetSlot(Other, out int after));
            Assert.AreNotEqual(before, after, "premise");
            Assert.AreEqual(generation, _rig.Model[after].Generation, "premise");
            Assert.IsFalse(_names.TryGet(Other, out _));
        }

        // FR-10: a vista recompõe o texto quando (id, versão) muda
        [Test]
        public void UnitNames_Version_ChangesOnlyWithData_NeverReused()
        {
            Appear(Other);
            var answer = PlayerName(Other, "Alice", "Grupo A", "", "", 0);
            _rig.Client.Deliver(answer);
            Assert.IsTrue(_names.TryGet(Other, out var name));
            int first = name.Version;
            _rig.Client.Deliver(answer);
            Assert.IsTrue(_names.TryGet(Other, out name));
            Assert.AreEqual(first, name.Version, "the same answer again");

            _rig.Client.Deliver(VanishPacket(Other, (byte)VanishReason.OutOfSight));
            Appear(Other);
            _rig.Client.Deliver(answer);
            Assert.IsTrue(_names.TryGet(Other, out name));
            int second = name.Version;
            Assert.AreNotEqual(first, second, "another generation");

            _names.Reset();
            _rig.Client.Deliver(answer);
            Assert.IsTrue(_names.TryGet(Other, out name));
            Assert.AreNotEqual(first, name.Version);
            Assert.AreNotEqual(second, name.Version);
        }

        [Test]
        public void UnitNames_NotInViewOrNoMap_SendsAndKeepsNothing()
        {
            _names.Request(NotInView);
            _names.Request(0);
            _rig.Client.Deliver(PlayerName(NotInView, "Bob", "", "", "", 0));
            Assert.AreEqual(0, Requests);
            Assert.AreEqual(0, _names.CachedCount);

            Appear(Player);
            _rig.Session.EndMap();
            _names.Request(Player);
            _rig.Client.Deliver(PlayerName(Player, "Alice", "", "", "", 0));
            Assert.AreEqual(0, Requests);
            Assert.IsFalse(_names.TryGet(Player, out _));
        }

        // Um servidor que troca de ids sem parar não faz o cache crescer sem limite
        [Test]
        public void UnitNames_Cache_StaysBounded()
        {
            int limit = _rig.Model.Capacity * 2;
            for (uint id = 3000000; id < 3000000 + limit + 10; id++)
            {
                Appear(id);
                _rig.Client.Deliver(NpcName(id, "Poring"));
                Assert.IsTrue(_names.TryGet(id, out _));
                _rig.Client.Deliver(VanishPacket(id, (byte)VanishReason.OutOfSight));
            }
            Assert.LessOrEqual(_names.CachedCount, limit);
        }

        // Spec, critério de sucesso: nada de lixo por frame
        [Test]
        public void UnitNames_KnownId_NoGcAlloc()
        {
            Appear(Player);
            _names.Request(Player);
            _rig.Client.Deliver(PlayerName(Player, "Alice", "", "", "", 0));
            TestDelegate frame = () =>
            {
                _names.Request(Player);
                _names.TryGet(Player, out _);
            };
            frame(); // aquece o JIT
            Assert.That(frame, Is.Not.AllocatingGCMemory());
            Assert.AreEqual(1, Requests);
        }

        int Requests => _rig.Client.SentCount(PacketIds.REQUEST_UNIT_NAME);

        // Um jogador precisa de id de personagem: tipo 0 sem ele é um monstro com aparência de classe.
        void Appear(uint id) => _rig.Client.Deliver(Stand(id, 100, 100, type: 0, gid: id, job: 1));

        static UNIT_NAME_ACK PlayerName(uint id, string name, string party, string guild, string position, int title) =>
            new UNIT_NAME_ACK(Wire.Concat(Hex(Le(id)), TestPackets.Text(name, 24), TestPackets.Text(party, 24),
                                          TestPackets.Text(guild, 24), TestPackets.Text(position, 24), Hex(Le((uint)title))));

        static UNIT_NAME_ACK_NPC NpcName(uint id, string name) =>
            new UNIT_NAME_ACK_NPC(Wire.Concat(Hex(Le(id)), Hex(Le(0)), TestPackets.Text(name, 24), TestPackets.Text("", 24)));
    }
}
