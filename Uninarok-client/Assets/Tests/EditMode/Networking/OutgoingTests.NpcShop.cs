using System;
using NUnit.Framework;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Packets.Out.Map;

namespace Uninarok.Networking.Tests
{
    // SPEC-0029 FR-1, FR-3, FR-8 (plano 4.1 e 6, T1.1): bytes dourados dos pedidos da loja de NPC, com os layouts conferidos
    // no fonte do Hercules. Escritos antes do código: cada caso é ativado por T1.2.
    public partial class OutgoingTests
    {
        const string ShopNpcHex = "81778E06";   // NpcID 110000001

        static byte[] ShopHex(string s)
        {
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16);
            return b;
        }

        static void AssertShopWrites<T>(T packet, string golden) where T : struct, IOutgoingPacket
        {
            byte[] expected = ShopHex(golden);
            Assert.AreEqual(expected.Length, packet.WireSize);
            var buffer = new byte[expected.Length];
            packet.Serialize(buffer);
            Assert.AreEqual(expected, buffer);
        }

        [Test, Ignore("pending T1.2")]
        public void NpcShop_NPC_SHOP_CHOICE_WritesGoldenBytes()
        {
            AssertShopWrites(new NPC_SHOP_CHOICE(110000001u, NPC_SHOP_CHOICE.Buy), "C500" + ShopNpcHex + "00");
            AssertShopWrites(new NPC_SHOP_CHOICE(110000001u, NPC_SHOP_CHOICE.Sell), "C500" + ShopNpcHex + "01");
        }

        [Test, Ignore("pending T1.2")]
        public void NpcShop_NPC_BUY_REQUEST_WritesGoldenBytes()
        {
            // ID, tamanho total (16), e duas entradas de 6 bytes: 10 de 501 (0x01F5) e 1 de 1201 (0x04B1).
            var p = new NPC_BUY_REQUEST(new[] { new NPC_BUY_REQUEST.Entry(10, 501), new NPC_BUY_REQUEST.Entry(1, 1201) });
            AssertShopWrites(p, "C800" + "1000" + "0A00" + "F5010000" + "0100" + "B1040000");
        }

        [Test, Ignore("pending T1.2")]
        public void NpcShop_NPC_BUY_REQUEST_WritesOneEntryPerRepeatedId()
        {
            // Equipamento não empilhável: o mesmo id vai em várias entradas de 1 (Hercules clif.cpp, H5).
            var one = new NPC_BUY_REQUEST.Entry(1, 1201);
            AssertShopWrites(new NPC_BUY_REQUEST(new[] { one, one, one }),
                "C800" + "1600" + "0100B1040000" + "0100B1040000" + "0100B1040000");
        }

        [Test, Ignore("pending T1.2")]
        public void NpcShop_NPC_BUY_REQUEST_WritesTheHeaderOnlyWhenEmpty() =>
            AssertShopWrites(new NPC_BUY_REQUEST(Array.Empty<NPC_BUY_REQUEST.Entry>()), "C800" + "0400");

        [Test, Ignore("pending T1.2")]
        public void NpcShop_NPC_SELL_REQUEST_WritesGoldenBytes()
        {
            // ID, tamanho total (12), e duas entradas de 4 bytes: índice 2 quantidade 5, índice 7 quantidade 1.
            var p = new NPC_SELL_REQUEST(new[] { new NPC_SELL_REQUEST.Entry(2, 5), new NPC_SELL_REQUEST.Entry(7, 1) });
            AssertShopWrites(p, "C900" + "0C00" + "0200" + "0500" + "0700" + "0100");
        }

        [Test, Ignore("pending T1.2")]
        public void NpcShop_NPC_SELL_REQUEST_WritesTheHeaderOnlyWhenEmpty() =>
            AssertShopWrites(new NPC_SELL_REQUEST(Array.Empty<NPC_SELL_REQUEST.Entry>()), "C900" + "0400");
    }
}
