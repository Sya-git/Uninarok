using System;
using System.Reflection;
using NUnit.Framework;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;

namespace Uninarok.Networking.Tests
{
    // SPEC-0028 FR-1 a FR-7, FR-11, FR-12 (plano 4.1 e 6, T1.3): pacotes da conversa com NPCs, com os layouts conferidos no
    // fonte do Hercules. O payload de entrada começa depois do ID e, nos pacotes de tamanho variável, depois do tamanho.
    // Escritos antes do código: cada caso é ativado pela tarefa que implementa o pacote.
    public partial class PacketDecodeTests
    {
        // NpcID 110000001 (0x068E7781) no fio.
        const uint Npc = 110000001u;
        const string NpcHex = "81778E06";

        static byte[] NpcPayload(params byte[] rest) => Wire.Concat(Hex(NpcHex), rest);

        // O ID e o tamanho (total no fio, -1 se variável) registrados no atributo do struct.
        static void AssertIncoming<T>(int id, int size) where T : struct
        {
            var declared = typeof(T).GetCustomAttribute<InPacketAttribute>();
            Assert.IsNotNull(declared, $"{typeof(T).Name} sem InPacket");
            Assert.AreEqual((id, size), ((int)declared.Id, declared.Size));
        }

        // Pacote cujo payload é só o NpcID: decodifica e recusa um byte a menos ou a mais.
        static void AssertOnlyNpcId<T>(int id, Func<byte[], uint> decode) where T : struct
        {
            AssertIncoming<T>(id, 6);
            Assert.AreEqual(Npc, decode(Hex(NpcHex)));
            Assert.Throws<PacketFormatException>(() => decode(new byte[3]));
            Assert.Throws<PacketFormatException>(() => decode(new byte[5]));
        }

        // ---- diálogo, entrada (FR-3, FR-4, FR-5) ----

        [Test, Ignore("pending T1.4")]
        public void NPC_DIALOG_TEXT_Decodes_AccentsAndColorCodes()
        {
            AssertIncoming<NPC_DIALOG_TEXT>(0x00B4, -1);
            // Bytes Windows-1252: os acentos são os do Latin-1 e 0x80 é o euro.
            var payload = NpcPayload(Wire.Concat(Text("Olá! ^FF0000Atenção^000000: 5", 29), new byte[] { 0x80, 0x00 }));
            var p = new NPC_DIALOG_TEXT(payload);
            Assert.AreEqual(Npc, p.NpcId);
            Assert.AreEqual("Olá! ^FF0000Atenção^000000: 5€", p.Text);
            Assert.Throws<PacketFormatException>(() => new NPC_DIALOG_TEXT(new byte[3]));
        }

        [Test, Ignore("pending T1.4")]
        public void NPC_DIALOG_NEXT_Decodes() =>
            AssertOnlyNpcId<NPC_DIALOG_NEXT>(0x00B5, b => new NPC_DIALOG_NEXT(b).NpcId);

        [Test, Ignore("pending T1.4")]
        public void NPC_DIALOG_CLOSE_Decodes() =>
            AssertOnlyNpcId<NPC_DIALOG_CLOSE>(0x00B6, b => new NPC_DIALOG_CLOSE(b).NpcId);

        [Test, Ignore("pending T1.4")]
        public void NPC_DIALOG_MENU_Decodes_RawOptionsWithAccents()
        {
            AssertIncoming<NPC_DIALOG_MENU>(0x00B7, -1);
            // As opções vazias ficam no texto cru: quem divide e descarta é o OwnNpcDialog.
            var p = new NPC_DIALOG_MENU(NpcPayload(Text("Armazém::Não, obrigado:\0", 24)));
            Assert.AreEqual(Npc, p.NpcId);
            Assert.AreEqual("Armazém::Não, obrigado:", p.Options);
            Assert.Throws<PacketFormatException>(() => new NPC_DIALOG_MENU(new byte[3]));
        }

        [Test, Ignore("pending T1.4")]
        public void NPC_DIALOG_CLEAR_Decodes() =>
            AssertOnlyNpcId<NPC_DIALOG_CLEAR>(0x08D6, b => new NPC_DIALOG_CLEAR(b).NpcId);

        // ---- pedidos de entrada, loja e ilustração (FR-6, FR-7, FR-11) ----

        [Test, Ignore("pending T1.5")]
        public void NPC_INPUT_NUMBER_Decodes() =>
            AssertOnlyNpcId<NPC_INPUT_NUMBER>(0x0142, b => new NPC_INPUT_NUMBER(b).NpcId);

        [Test, Ignore("pending T1.5")]
        public void NPC_INPUT_TEXT_Decodes() =>
            AssertOnlyNpcId<NPC_INPUT_TEXT>(0x01D4, b => new NPC_INPUT_TEXT(b).NpcId);

        [Test, Ignore("pending T1.5")]
        public void NPC_SHOP_SELECT_Decodes() =>
            AssertOnlyNpcId<NPC_SHOP_SELECT>(0x00C4, b => new NPC_SHOP_SELECT(b).NpcId);

        [Test, Ignore("pending T1.5")]
        public void NPC_ILLUSTRATION_Decodes_NameAndPosition()
        {
            AssertIncoming<NPC_ILLUSTRATION>(0x01B3, 67);
            var shown = new NPC_ILLUSTRATION(Wire.Concat(Text("kafra_01", 64), new byte[] { 2 }));
            Assert.AreEqual(("kafra_01", (byte)2), (shown.Image, shown.Position));

            var hidden = new NPC_ILLUSTRATION(Wire.Concat(Text("", 64), new byte[] { 255 }));
            Assert.AreEqual(("", (byte)255), (hidden.Image, hidden.Position));

            // Nome sem NUL ocupa os 64 bytes, sem avançar sobre a posição.
            var full = new NPC_ILLUSTRATION(Wire.Concat(Text(new string('a', 64), 64), new byte[] { 4 }));
            Assert.AreEqual((new string('a', 64), (byte)4), (full.Image, full.Position));

            Assert.Throws<PacketFormatException>(() => new NPC_ILLUSTRATION(new byte[64]));
            Assert.Throws<PacketFormatException>(() => new NPC_ILLUSTRATION(new byte[66]));
        }

        // ---- armazém e barra de progresso, entrada (FR-11, FR-12) ----

        [Test, Ignore("pending T1.6")]
        public void STORAGE_COUNT_Decodes()
        {
            AssertIncoming<STORAGE_COUNT>(0x00F2, 6);
            var p = new STORAGE_COUNT(Hex("0500" + "5802"));
            Assert.AreEqual((5, 600), ((int)p.Amount, (int)p.Max));
            Assert.Throws<PacketFormatException>(() => new STORAGE_COUNT(new byte[3]));
            Assert.Throws<PacketFormatException>(() => new STORAGE_COUNT(new byte[5]));
        }

        [Test, Ignore("pending T1.6")]
        public void PROGRESS_BAR_Decodes()
        {
            AssertIncoming<PROGRESS_BAR>(0x02F0, 10);
            var p = new PROGRESS_BAR(Hex("00FF0000" + "0A000000"));
            Assert.AreEqual((0x0000FF00u, 10u), (p.Color, p.Seconds));
            Assert.Throws<PacketFormatException>(() => new PROGRESS_BAR(new byte[7]));
            Assert.Throws<PacketFormatException>(() => new PROGRESS_BAR(new byte[9]));
        }

        [Test, Ignore("pending T1.6")]
        public void PROGRESS_CANCEL_Decodes_EmptyPayload()
        {
            AssertIncoming<PROGRESS_CANCEL>(0x02F2, 2);
            Assert.DoesNotThrow(() => new PROGRESS_CANCEL(ReadOnlySpan<byte>.Empty));
            Assert.Throws<PacketFormatException>(() => new PROGRESS_CANCEL(new byte[1]));
        }

        // ---- saída: clique, menu e avanço (FR-1, FR-4, FR-5) ----

        [Test, Ignore("pending T1.7")]
        public void NPC_CLICK_WritesGoldenBytes()
        {
            var p = new NPC_CLICK(Npc);
            AssertWrites(7, b => p.Serialize(b), p.WireSize, Hex("9000" + NpcHex + "01"));
        }

        [Test, Ignore("pending T1.7")]
        public void NPC_MENU_CHOICE_WritesGoldenBytes()
        {
            var second = new NPC_MENU_CHOICE(Npc, 2);
            AssertWrites(7, b => second.Serialize(b), second.WireSize, Hex("B800" + NpcHex + "02"));
            var cancel = new NPC_MENU_CHOICE(Npc, 255);
            AssertWrites(7, b => cancel.Serialize(b), cancel.WireSize, Hex("B800" + NpcHex + "FF"));
        }

        [Test, Ignore("pending T1.7")]
        public void NPC_NEXT_REQUEST_WritesGoldenBytes()
        {
            var p = new NPC_NEXT_REQUEST(Npc);
            AssertWrites(6, b => p.Serialize(b), p.WireSize, Hex("B900" + NpcHex));
        }

        // ---- saída: respostas e fechamento (FR-4, FR-6) ----

        [Test, Ignore("pending T1.8")]
        public void NPC_NUMBER_ANSWER_WritesGoldenBytes()
        {
            var p = new NPC_NUMBER_ANSWER(Npc, 100);
            AssertWrites(10, b => p.Serialize(b), p.WireSize, Hex("4301" + NpcHex + "64000000"));
        }

        [Test, Ignore("pending T1.8")]
        public void NPC_CLOSE_REQUEST_WritesGoldenBytes()
        {
            var p = new NPC_CLOSE_REQUEST(Npc);
            AssertWrites(6, b => p.Serialize(b), p.WireSize, Hex("4601" + NpcHex));
        }

        [Test, Ignore("pending T1.8")]
        public void NPC_TEXT_ANSWER_WritesAccentsAndNul()
        {
            // ID, tamanho total (13), NpcID, "ação" em Windows-1252 e NUL.
            var p = new NPC_TEXT_ANSWER(Npc, "ação");
            AssertWrites(13, b => p.Serialize(b), p.WireSize, Hex("D501" + "0D00" + NpcHex + "61E7E36F" + "00"));
        }

        [Test, Ignore("pending T1.8")]
        public void NPC_TEXT_ANSWER_CutsAt70BytesPlusNul()
        {
            // 69 'x', 'é' no 70º byte e o excesso cortado: 8 de cabeçalho e NpcID, 70 de texto e o NUL.
            var p = new NPC_TEXT_ANSWER(Npc, new string('x', 69) + "é" + "sobra");
            var golden = Wire.Concat(Hex("D501" + "4F00" + NpcHex), Text(new string('x', 69) + "é", 71));
            AssertWrites(79, b => p.Serialize(b), p.WireSize, golden);
        }

        // ---- saída: armazém e barra de progresso (FR-11, FR-12) ----

        [Test, Ignore("pending T1.9")]
        public void STORAGE_CLOSE_REQUEST_WritesTheHeaderOnly()
        {
            var p = new STORAGE_CLOSE_REQUEST();
            AssertWrites(2, b => p.Serialize(b), p.WireSize, Hex("F700"));
        }

        [Test, Ignore("pending T1.9")]
        public void PROGRESS_DONE_WritesTheHeaderOnly()
        {
            var p = new PROGRESS_DONE();
            AssertWrites(2, b => p.Serialize(b), p.WireSize, Hex("F102"));
        }
    }
}
