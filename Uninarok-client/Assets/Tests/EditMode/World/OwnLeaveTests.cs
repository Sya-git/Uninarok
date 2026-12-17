using NUnit.Framework;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using static Uninarok.World.Tests.OwnInventoryTests;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0024 FR-7 (PLAN-0024 §4.2, T1.7/T1.8): ressurreição no lugar pelo OwnLeave, com a conexão simulada.
    public class OwnLeaveTests
    {
        const byte UsableType = 0;

        static void Carry(Rig rig, uint itemId) =>
            rig.Client.Deliver(new INVENTORY_LIST_NORMAL(Hex("00" + Normal(2, itemId, UsableType, 1))));

        static void Die(Rig rig) => rig.Client.Deliver(VanishPacket(rig.Model.OwnId, (byte)VanishReason.Died));

        // Cadeia de itens de ressurreição: 7621, 6293, 6316.
        [TestCase(7621)]
        [TestCase(6293)]
        [TestCase(6316)]
        public void CanResurrect_ComItemDaCadeiaEMorto_EVerdadeiro(int itemId)
        {
            using var rig = new Rig().ToInGame();
            Carry(rig, (uint)itemId);
            Die(rig);
            Assert.IsTrue(rig.Session.Leave.CanResurrect);
        }

        [Test]
        public void CanResurrect_SemItem_EFalso()
        {
            using var rig = new Rig().ToInGame();
            Carry(rig, 501); // um item fora da cadeia
            Die(rig);
            Assert.IsFalse(rig.Session.Leave.CanResurrect);
        }

        [Test]
        public void CanResurrect_ComItemEVivo_EFalso()
        {
            using var rig = new Rig().ToInGame();
            Carry(rig, 7621);
            // O personagem padrão do teste tem HP 0 e entra morto: põe de pé como a ressurreição faz.
            rig.Model.SetState(rig.Model.OwnId, EntityState.Standing);
            Assert.IsFalse(rig.Session.Leave.CanResurrect);
        }

        // Envia 0x0292 (STANDING_RESURRECTION).
        [Test]
        public void ResurrectInPlace_EnviaPacote0x0292()
        {
            using var rig = new Rig().ToInGame();
            Carry(rig, 7621);
            Die(rig);
            Assert.IsTrue(rig.Session.Leave.ResurrectInPlace());
            Assert.AreEqual(1, rig.Client.SentCount(PacketIds.STANDING_RESURRECTION));
        }

        [Test]
        public void ResurrectInPlace_SemPoder_NaoEnviaNada()
        {
            using var rig = new Rig().ToInGame();
            Die(rig);
            Assert.IsFalse(rig.Session.Leave.ResurrectInPlace());
            Assert.AreEqual(0, rig.Client.SentCount(PacketIds.STANDING_RESURRECTION));
        }
    }
}
