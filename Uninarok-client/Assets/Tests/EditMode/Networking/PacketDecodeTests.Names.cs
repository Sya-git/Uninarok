using NUnit.Framework;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;

namespace Uninarok.Networking.Tests
{
    // SPEC-0021 FR-7, FR-8 (plan 4.6): pacotes de nome de unidade, com bytes montados do layout.
    public partial class PacketDecodeTests
    {
        const int NameBytes = 24;

        [Test]
        public void REQUEST_UNIT_NAME_Serialize()
        {
            var packet = new REQUEST_UNIT_NAME(0x01020304u);
            Assert.AreEqual(6, REQUEST_UNIT_NAME.Size);
            Assert.AreEqual(Hex("6803" + "04030201"), Serialized(packet));
        }

        [Test]
        public void UNIT_NAME_ACK_Parse()
        {
            // UnitId 2000001, quatro textos de 24 bytes, TitleId 1005
            var payload = Wire.Concat(
                Hex("81841E00"),
                TestPackets.Text("Alice", NameBytes),
                TestPackets.Text("Grupo A", NameBytes),
                TestPackets.Text("Guilda B", NameBytes),
                TestPackets.Text("Cargo C", NameBytes),
                Hex("ED030000"));
            Assert.AreEqual(UNIT_NAME_ACK.Size - 2, payload.Length);

            var p = new UNIT_NAME_ACK(payload);
            Assert.AreEqual(2000001u, p.UnitId);
            Assert.AreEqual("Alice", p.Name.ToString());
            Assert.AreEqual("Grupo A", p.Party.ToString());
            Assert.AreEqual("Guilda B", p.Guild.ToString());
            Assert.AreEqual("Cargo C", p.Position.ToString());
            Assert.AreEqual(1005, p.TitleId);

            // UnitId negativo (disfarce próprio) vira positivo: -2000001
            Hex("7F7BE1FF").CopyTo(payload, 0);
            Assert.AreEqual(2000001u, new UNIT_NAME_ACK(payload).UnitId);

            // Pior caso em UTF-8: 23 caracteres de 3 bytes (0x80 = euro) não podem ser cortados
            for (int i = 0; i < NameBytes - 1; i++) payload[4 + i] = 0x80;
            Assert.AreEqual(new string('\u20AC', NameBytes - 1), new UNIT_NAME_ACK(payload).Name.ToString());

            Assert.Throws<PacketFormatException>(() => new UNIT_NAME_ACK(new byte[103]));
            Assert.Throws<PacketFormatException>(() => new UNIT_NAME_ACK(new byte[105]));
        }

        [Test]
        public void UNIT_NAME_ACK_NPC_Parse()
        {
            // UnitId 110000001, GroupId e Title preenchidos para provar que o nome sai do deslocamento certo
            var payload = Wire.Concat(
                Hex("81778E06"),
                Hex("07000000"),
                TestPackets.Text("Kafra#prt", NameBytes),
                TestPackets.Text("ignorado", NameBytes));
            Assert.AreEqual(UNIT_NAME_ACK_NPC.Size - 2, payload.Length);

            var p = new UNIT_NAME_ACK_NPC(payload);
            Assert.AreEqual(110000001u, p.UnitId);
            Assert.AreEqual("Kafra#prt", p.Name.ToString());

            // UnitId negativo vira positivo: -110000001
            Hex("7F8871F9").CopyTo(payload, 0);
            Assert.AreEqual(110000001u, new UNIT_NAME_ACK_NPC(payload).UnitId);

            // Pior caso em UTF-8, como no pacote de jogador: o nome começa depois de gid e groupId
            for (int i = 0; i < NameBytes - 1; i++) payload[8 + i] = 0x80;
            Assert.AreEqual(new string('€', NameBytes - 1), new UNIT_NAME_ACK_NPC(payload).Name.ToString());

            Assert.Throws<PacketFormatException>(() => new UNIT_NAME_ACK_NPC(new byte[55]));
            Assert.Throws<PacketFormatException>(() => new UNIT_NAME_ACK_NPC(new byte[57]));
        }
    }
}
