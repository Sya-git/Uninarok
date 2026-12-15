using NUnit.Framework;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Packets.In.Map;

namespace Uninarok.Networking.Tests
{
    // SPEC-0027 FR-2, FR-8, FR-9, FR-10 (plano 4.1 e 6, T1.1): pacotes de atributos, munição e Exibir Equip. O payload
    // começa depois do ID.
    public partial class PacketDecodeTests
    {
        [Test, Ignore("pending T1.3")]
        public void STATUS_INITIAL_Parse()
        {
            var payload = Hex(
                "3000"                                  // pontos 48
                + "0102" + "0304" + "0506"              // Str, Agi, Vit: valor e custo
                + "0708" + "090A" + "0B0C"              // Int, Dex, Luk
                + "6500" + "6600" + "6700" + "6800"     // atk, atk2, matk, matk2
                + "6900" + "6A00" + "6B00" + "6C00"     // def, def2, mdef, mdef2
                + "6D00" + "6E00" + "6F00" + "7000"     // hit, flee, flee2, crit
                + "2C01"                                // aspd 300
                + "FFFF");                              // plusASPD, pulado
            Assert.AreEqual(44 - 2, payload.Length);

            var p = new STATUS_INITIAL(payload);
            Assert.AreEqual(48, p.Points);
            Assert.AreEqual((1, 2, 3, 4, 5, 6), ((int)p.Str, (int)p.StrCost, (int)p.Agi, (int)p.AgiCost, (int)p.Vit, (int)p.VitCost));
            Assert.AreEqual((7, 8, 9, 10, 11, 12), ((int)p.Int, (int)p.IntCost, (int)p.Dex, (int)p.DexCost, (int)p.Luk, (int)p.LukCost));
            Assert.AreEqual((101, 102, 103, 104), ((int)p.Atk, (int)p.Atk2, (int)p.Matk, (int)p.Matk2));
            Assert.AreEqual((105, 106, 107, 108), ((int)p.Def, (int)p.Def2, (int)p.Mdef, (int)p.Mdef2));
            Assert.AreEqual((109, 110, 111, 112), ((int)p.Hit, (int)p.Flee, (int)p.Flee2, (int)p.Crit));
            Assert.AreEqual(300, p.Aspd);

            Assert.Throws<PacketFormatException>(() => new STATUS_INITIAL(new byte[41]));
            Assert.Throws<PacketFormatException>(() => new STATUS_INITIAL(new byte[43]));
        }

        [Test, Ignore("pending T1.4")]
        public void STATUS_UP_ACK_Parse()
        {
            var p = new STATUS_UP_ACK(Hex("0D00" + "01" + "63"));
            Assert.AreEqual(13, p.StatusId);
            Assert.IsTrue(p.Ok);
            Assert.AreEqual(99, p.Value);
            Assert.IsFalse(new STATUS_UP_ACK(Hex("0D00" + "00" + "63")).Ok);

            Assert.Throws<PacketFormatException>(() => new STATUS_UP_ACK(new byte[3]));
            Assert.Throws<PacketFormatException>(() => new STATUS_UP_ACK(new byte[5]));
        }

        [Test, Ignore("pending T1.4")]
        public void STATUS_COST_Parse()
        {
            var p = new STATUS_COST(Hex("2000" + "05")); // SP_USTR (32)
            Assert.AreEqual(32, p.StatusId);
            Assert.AreEqual(5, p.Cost);

            Assert.Throws<PacketFormatException>(() => new STATUS_COST(new byte[2]));
            Assert.Throws<PacketFormatException>(() => new STATUS_COST(new byte[4]));
        }

        [Test, Ignore("pending T1.4")]
        public void ARROW_EQUIP_Parse()
        {
            Assert.AreEqual(0x0102, new ARROW_EQUIP(Hex("0201")).Index);

            Assert.Throws<PacketFormatException>(() => new ARROW_EQUIP(new byte[1]));
            Assert.Throws<PacketFormatException>(() => new ARROW_EQUIP(new byte[3]));
        }

        [Test, Ignore("pending T1.4")]
        public void STATUS_VALUE_Parse()
        {
            var p = new STATUS_VALUE(Hex("12000000" + "2C010000" + "FBFFFFFF")); // SP_LUK (18), 300, -5
            Assert.AreEqual(18u, p.StatusId);
            Assert.AreEqual(300, p.Base);
            Assert.AreEqual(-5, p.Bonus);

            Assert.Throws<PacketFormatException>(() => new STATUS_VALUE(new byte[11]));
            Assert.Throws<PacketFormatException>(() => new STATUS_VALUE(new byte[13]));
        }

        [Test, Ignore("pending T1.4")]
        public void CONFIG_NOTIFY_Parse()
        {
            Assert.IsTrue(new CONFIG_NOTIFY(Hex("01")).ShowEquip);
            Assert.IsFalse(new CONFIG_NOTIFY(Hex("00")).ShowEquip);

            Assert.Throws<PacketFormatException>(() => new CONFIG_NOTIFY(new byte[0]));
            Assert.Throws<PacketFormatException>(() => new CONFIG_NOTIFY(new byte[2]));
        }
    }
}
