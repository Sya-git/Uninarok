using System;
using NUnit.Framework;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Packets.In.Map;

namespace Uninarok.Networking.Tests
{
    // SPEC-0029 FR-1, FR-2, FR-3, FR-6, FR-8 (plano 4.1 e 6, T1.1): pacotes de entrada da loja de NPC, com os layouts
    // conferidos no fonte do Hercules. O payload começa depois do ID e, nos de tamanho variável, depois do tamanho.
    // Escritos antes do código: cada caso é ativado por T1.2.
    public partial class PacketDecodeTests
    {
        static byte[] U16(int v) => BitConverter.GetBytes((ushort)v);
        static byte[] U32(uint v) => BitConverter.GetBytes(v);

        // 19 bytes: u32 itemId, u32 preço, u32 preço com desconto, u8 tipo, u16 viewSprite, u32 location.
        static byte[] BuyItem(uint id, uint price, uint discount, byte type, int view, uint location) =>
            Wire.Concat(U32(id), U32(price), U32(discount), new[] { type }, U16(view), U32(location));

        // 10 bytes: u16 índice, u32 preço, u32 preço com sobrepreço.
        static byte[] SellItem(int index, uint price, uint overcharge) => Wire.Concat(U16(index), U32(price), U32(overcharge));

        // ---- 0x0B77, lista de compra (FR-1, FR-2, FR-6) ----

        [Test, Ignore("pending T1.2")]
        public void NpcShop_NPC_BUY_LIST_Decodes_EmptyList()
        {
            AssertIncoming<NPC_BUY_LIST>(0x0B77, -1);
            Assert.AreEqual(0, new NPC_BUY_LIST(Array.Empty<byte>()).Items.Length);
        }

        [Test, Ignore("pending T1.2")]
        public void NpcShop_NPC_BUY_LIST_Decodes_OneEntry()
        {
            var p = new NPC_BUY_LIST(BuyItem(501, 50, 46, 2, 501, 0));
            Assert.AreEqual(1, p.Items.Length);
            var item = p.Items[0];
            Assert.AreEqual((501u, 50u, 46u), (item.ItemId, item.Price, item.DiscountPrice));
            Assert.AreEqual((byte)2, item.ItemType);
            Assert.AreEqual((ushort)501, item.ViewSprite);
            Assert.AreEqual(0u, item.Location);
        }

        [Test, Ignore("pending T1.2")]
        public void NpcShop_NPC_BUY_LIST_Decodes_SeveralEntries()
        {
            var p = new NPC_BUY_LIST(Wire.Concat(
                BuyItem(501, 50, 50, 0, 501, 0),
                BuyItem(1201, 1000, 900, 5, 1201, 2),
                BuyItem(2301, 10000, 10000, 4, 2301, 16)));
            Assert.AreEqual(3, p.Items.Length);
            Assert.AreEqual((1201u, 1000u, 900u, (byte)5), (p.Items[1].ItemId, p.Items[1].Price, p.Items[1].DiscountPrice, p.Items[1].ItemType));
            Assert.AreEqual((2301u, (byte)4, 16u), (p.Items[2].ItemId, p.Items[2].ItemType, p.Items[2].Location));
        }

        [Test, Ignore("pending T1.2")]
        public void NpcShop_NPC_BUY_LIST_RejectsARemainderThatDoesNotCloseTheItemSize()
        {
            Assert.Throws<PacketFormatException>(() => new NPC_BUY_LIST(new byte[18]));
            Assert.Throws<PacketFormatException>(() => new NPC_BUY_LIST(Wire.Concat(BuyItem(501, 50, 50, 0, 501, 0), new byte[1])));
        }

        // ---- 0x00C7, lista de venda (FR-3, FR-6) ----

        [Test, Ignore("pending T1.2")]
        public void NpcShop_NPC_SELL_LIST_Decodes_EmptyList()
        {
            AssertIncoming<NPC_SELL_LIST>(0x00C7, -1);
            Assert.AreEqual(0, new NPC_SELL_LIST(Array.Empty<byte>()).Items.Length);
        }

        [Test, Ignore("pending T1.2")]
        public void NpcShop_NPC_SELL_LIST_Decodes_OneEntry()
        {
            var p = new NPC_SELL_LIST(SellItem(7, 25, 27));
            Assert.AreEqual(1, p.Items.Length);
            Assert.AreEqual(((ushort)7, 25u, 27u), (p.Items[0].Index, p.Items[0].Price, p.Items[0].OverchargePrice));
        }

        [Test, Ignore("pending T1.2")]
        public void NpcShop_NPC_SELL_LIST_Decodes_SeveralEntries()
        {
            var p = new NPC_SELL_LIST(Wire.Concat(SellItem(2, 10, 10), SellItem(9, 500, 550), SellItem(40, 1, 1)));
            Assert.AreEqual(3, p.Items.Length);
            Assert.AreEqual(((ushort)9, 500u, 550u), (p.Items[1].Index, p.Items[1].Price, p.Items[1].OverchargePrice));
            Assert.AreEqual((ushort)40, p.Items[2].Index);
        }

        [Test, Ignore("pending T1.2")]
        public void NpcShop_NPC_SELL_LIST_RejectsARemainderThatDoesNotCloseTheItemSize()
        {
            Assert.Throws<PacketFormatException>(() => new NPC_SELL_LIST(new byte[9]));
            Assert.Throws<PacketFormatException>(() => new NPC_SELL_LIST(Wire.Concat(SellItem(2, 10, 10), new byte[3])));
        }

        // ---- 0x00CA e 0x00CB, resultados (FR-8) ----

        [Test, Ignore("pending T1.2")]
        public void NpcShop_NPC_BUY_RESULT_Decodes()
        {
            AssertIncoming<NPC_BUY_RESULT>(0x00CA, 3);
            Assert.AreEqual((byte)0, new NPC_BUY_RESULT(new byte[] { 0 }).Result);
            Assert.AreEqual((byte)9, new NPC_BUY_RESULT(new byte[] { 9 }).Result);
            Assert.Throws<PacketFormatException>(() => new NPC_BUY_RESULT(Array.Empty<byte>()));
            Assert.Throws<PacketFormatException>(() => new NPC_BUY_RESULT(new byte[2]));
        }

        [Test, Ignore("pending T1.2")]
        public void NpcShop_NPC_SELL_RESULT_Decodes()
        {
            AssertIncoming<NPC_SELL_RESULT>(0x00CB, 3);
            Assert.AreEqual((byte)1, new NPC_SELL_RESULT(new byte[] { 1 }).Result);
            Assert.Throws<PacketFormatException>(() => new NPC_SELL_RESULT(Array.Empty<byte>()));
            Assert.Throws<PacketFormatException>(() => new NPC_SELL_RESULT(new byte[2]));
        }
    }
}
