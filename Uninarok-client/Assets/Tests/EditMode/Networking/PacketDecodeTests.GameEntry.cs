using System;
using NUnit.Framework;
using Unity.Collections;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets.In.Character;
using Uninarok.Networking.Packets.In.Login;
using Uninarok.Networking.Packets.Out.Character;

namespace Uninarok.Networking.Tests
{
    // SPEC-0023 (plan 4.2, 6): pacotes da entrada no jogo, com bytes dourados conforme o fonte do Hercules.
    // O payload de entrada começa depois do ID e, nos pacotes de tamanho variável, depois do tamanho.
    public partial class PacketDecodeTests
    {
        static void AssertWrites(int wireSize, Action<byte[]> serialize, int actualWireSize, byte[] golden)
        {
            Assert.AreEqual(wireSize, actualWireSize);
            var buf = new byte[wireSize];
            serialize(buf);
            Assert.AreEqual(golden, buf);
        }

        // ---- REFUSE_LOGIN_R2 (0x083E, 26), FR-4 ----

        [Test, Ignore("pending T1.9")]
        public void REFUSE_LOGIN_R2_Decodes_ErrorCodeAndBlockDate()
        {
            var payload = Wire.Concat(new byte[] { 0x05, 0x01, 0x00, 0x00 }, Text("2027-01-01", 20));
            var p = new REFUSE_LOGIN_R2(payload);
            Assert.AreEqual(0x0105, p.ErrorCode);
            Assert.AreEqual("2027-01-01", p.BlockDate.ToString());
            Assert.Throws<PacketFormatException>(() => new REFUSE_LOGIN_R2(new byte[23]));
            Assert.Throws<PacketFormatException>(() => new REFUSE_LOGIN_R2(new byte[25]));
        }

        // ---- PINCODE_MAKESTATE (0x08BB, 8), FR-8 ----

        [Test, Ignore("pending T1.5")]
        public void PINCODE_MAKESTATE_Decodes_StateAndSeed()
        {
            var p = new PINCODE_MAKESTATE(new byte[] { 0x01, 0x00, 0x34, 0x12, 0x00, 0x00 });
            Assert.AreEqual(1, p.State);
            Assert.AreEqual(0x1234, p.PincodeSeed);
            Assert.Throws<PacketFormatException>(() => new PINCODE_MAKESTATE(new byte[5]));
            Assert.Throws<PacketFormatException>(() => new PINCODE_MAKESTATE(new byte[7]));
        }

        // ---- PINCODE_EDITSTATE (0x08BF, 8), FR-8 ----

        [Test, Ignore("pending T1.5")]
        public void PINCODE_EDITSTATE_Decodes_StateAndSeed()
        {
            var p = new PINCODE_EDITSTATE(new byte[] { 0x02, 0x00, 0x78, 0x56, 0x00, 0x00 });
            Assert.AreEqual(2, p.State);
            Assert.AreEqual(0x5678, p.PincodeSeed);
            Assert.Throws<PacketFormatException>(() => new PINCODE_EDITSTATE(new byte[5]));
            Assert.Throws<PacketFormatException>(() => new PINCODE_EDITSTATE(new byte[7]));
        }

        // ---- PINCODE_LOGINSTATE3 (0x0AE9, 13), FR-7 ----

        [Test, Ignore("pending T1.5")]
        public void PINCODE_LOGINSTATE3_Decodes()
        {
            var p = new PINCODE_LOGINSTATE3(new byte[] { 0x78, 0x56, 0x34, 0x12, 0x81, 0x84, 0x1E, 0x00, 0x08, 0x00, 0x01 });
            Assert.AreEqual(0x12345678, p.PincodeSeed);
            Assert.AreEqual(2000001, p.AccountId);
            Assert.AreEqual(8, p.State);
            Assert.AreEqual(1, p.Flag);
            Assert.Throws<PacketFormatException>(() => new PINCODE_LOGINSTATE3(new byte[10]));
            Assert.Throws<PacketFormatException>(() => new PINCODE_LOGINSTATE3(new byte[12]));
        }

        // ---- CHARACTER_DELETE_RESERVED (0x0828, 14), FR-15 ----

        [Test, Ignore("pending T1.7")]
        public void CHARACTER_DELETE_RESERVED_Decodes()
        {
            var p = new CHARACTER_DELETE_RESERVED(new byte[] { 0xF1, 0x49, 0x02, 0x00, 0x01, 0x00, 0x00, 0x00, 0x80, 0x51, 0x01, 0x00 });
            Assert.AreEqual(150001, p.CharId);
            Assert.AreEqual(1, p.Result);
            Assert.AreEqual(86400, p.Seconds);
            Assert.Throws<PacketFormatException>(() => new CHARACTER_DELETE_RESERVED(new byte[11]));
            Assert.Throws<PacketFormatException>(() => new CHARACTER_DELETE_RESERVED(new byte[13]));
        }

        // ---- CHARACTER_DELETE_ACCEPTED (0x082A, 10), FR-16 ----

        [Test, Ignore("pending T1.7")]
        public void CHARACTER_DELETE_ACCEPTED_Decodes()
        {
            var p = new CHARACTER_DELETE_ACCEPTED(new byte[] { 0xF1, 0x49, 0x02, 0x00, 0x05, 0x00, 0x00, 0x00 });
            Assert.AreEqual(150001, p.CharId);
            Assert.AreEqual(5, p.Result);
            Assert.Throws<PacketFormatException>(() => new CHARACTER_DELETE_ACCEPTED(new byte[7]));
            Assert.Throws<PacketFormatException>(() => new CHARACTER_DELETE_ACCEPTED(new byte[9]));
        }

        // ---- CHARACTER_DELETE_CANCELLED (0x082C, 10), FR-15 ----

        [Test, Ignore("pending T1.7")]
        public void CHARACTER_DELETE_CANCELLED_Decodes()
        {
            var p = new CHARACTER_DELETE_CANCELLED(new byte[] { 0xF1, 0x49, 0x02, 0x00, 0x02, 0x00, 0x00, 0x00 });
            Assert.AreEqual(150001, p.CharId);
            Assert.AreEqual(2, p.Result);
            Assert.Throws<PacketFormatException>(() => new CHARACTER_DELETE_CANCELLED(new byte[7]));
            Assert.Throws<PacketFormatException>(() => new CHARACTER_DELETE_CANCELLED(new byte[9]));
        }

        // ---- CHARACTER_SLOT_MOVED (0x0B70, variável, 8 bytes no fio), FR-12 ----

        [Test, Ignore("pending T1.10")]
        public void CHARACTER_SLOT_MOVED_Decodes_Result()
        {
            var p = new CHARACTER_SLOT_MOVED(new byte[] { 0x01, 0x00, 0x00, 0x00 });
            Assert.AreEqual(1, p.Result);
            Assert.Throws<PacketFormatException>(() => new CHARACTER_SLOT_MOVED(new byte[3]));
            Assert.Throws<PacketFormatException>(() => new CHARACTER_SLOT_MOVED(new byte[5]));
        }

        // ---- CHARACTER_PAGE_DATA (0x0B72, variável), FR-9 e FR-15 ----

        [Test, Ignore("pending T1.12")]
        public void CHARACTER_PAGE_DATA_Decodes_TwoRecords()
        {
            var p = new CHARACTER_PAGE_DATA(Wire.Concat(CharInfoBytes(1, "One", 0), CharInfoBytes(2, "Two", 16)));
            Assert.AreEqual(2, p.Characters.Length);
            Assert.AreEqual("One", p.Characters[0].Name.ToString());
            Assert.AreEqual(2, p.Characters[1].CharId);
            Assert.AreEqual(16, p.Characters[1].Slot);
        }

        [Test, Ignore("pending T1.12")]
        public void CHARACTER_PAGE_DATA_DecodesAnEmptyPage_AndRejectsPartialRecords()
        {
            Assert.AreEqual(0, new CHARACTER_PAGE_DATA(ReadOnlySpan<byte>.Empty).Characters.Length);
            Assert.Throws<PacketFormatException>(() => new CHARACTER_PAGE_DATA(new byte[CharInfo.WireSize + 1]));
        }

        // ---- slot do CharInfo em 1 byte mais 1 ignorado, FR-9 e FR-12 ----

        [Test, Ignore("pending T1.11")]
        public void CharInfo_ReadsTheSlotFromOneByte_AndIgnoresTheNext()
        {
            const int SlotOffset = 138;
            var buf = CharInfoBytes(150001, "Poring", 2);
            buf[SlotOffset + 1] = 0x01;                     // segundo byte: não faz parte do slot
            buf[SlotOffset + 2] = 0x07;                     // Rename, o campo seguinte, continua alinhado

            var r = new PacketReader(buf);
            var c = CharInfo.Read(ref r);

            Assert.AreEqual(175, CharInfo.WireSize);
            Assert.AreEqual(0, r.Remaining);
            Assert.AreEqual(2, c.Slot);
            Assert.AreEqual(7, c.Rename);
            Assert.AreEqual("prontera", c.MapName.ToString());
        }

        // ---- PIN, saída (FR-7, FR-8) ----

        [Test, Ignore("pending T1.6")]
        public void PINCODE_CHECK_WritesGoldenBytes()
        {
            var p = new PINCODE_CHECK(2000001, new FixedString32Bytes("0123"));
            AssertWrites(10, b => p.Serialize(b), p.WireSize,
                new byte[] { 0xB8, 0x08, 0x81, 0x84, 0x1E, 0x00, 0x30, 0x31, 0x32, 0x33 });
        }

        [Test, Ignore("pending T1.6")]
        public void PINCODE_SETNEW_WritesGoldenBytes()
        {
            var p = new PINCODE_SETNEW(2000001, new FixedString32Bytes("9876"));
            AssertWrites(10, b => p.Serialize(b), p.WireSize,
                new byte[] { 0xBA, 0x08, 0x81, 0x84, 0x1E, 0x00, 0x39, 0x38, 0x37, 0x36 });
        }

        [Test, Ignore("pending T1.6")]
        public void PINCODE_CHANGE_WritesGoldenBytes()
        {
            var p = new PINCODE_CHANGE(2000001, new FixedString32Bytes("0123"), new FixedString32Bytes("4567"));
            AssertWrites(14, b => p.Serialize(b), p.WireSize,
                new byte[] { 0xBE, 0x08, 0x81, 0x84, 0x1E, 0x00, 0x30, 0x31, 0x32, 0x33, 0x34, 0x35, 0x36, 0x37 });
        }

        [Test, Ignore("pending T1.6")]
        public void PINCODE_WINDOW_REQUEST_WritesGoldenBytes()
        {
            var p = new PINCODE_WINDOW_REQUEST(2000001);
            AssertWrites(6, b => p.Serialize(b), p.WireSize, new byte[] { 0xC5, 0x08, 0x81, 0x84, 0x1E, 0x00 });
        }

        // ---- exclusão, saída (FR-15, FR-16) ----

        [Test, Ignore("pending T1.8")]
        public void CHARACTER_DELETE_RESERVE_WritesGoldenBytes()
        {
            var p = new CHARACTER_DELETE_RESERVE(150001);
            AssertWrites(6, b => p.Serialize(b), p.WireSize, new byte[] { 0x27, 0x08, 0xF1, 0x49, 0x02, 0x00 });
        }

        [Test, Ignore("pending T1.8")]
        public void CHARACTER_DELETE_ACCEPT_WritesGoldenBytes()
        {
            var p = new CHARACTER_DELETE_ACCEPT(150001, new FixedString32Bytes("991231"));
            AssertWrites(12, b => p.Serialize(b), p.WireSize,
                new byte[] { 0x29, 0x08, 0xF1, 0x49, 0x02, 0x00, 0x39, 0x39, 0x31, 0x32, 0x33, 0x31 });
        }

        [Test, Ignore("pending T1.8")]
        public void CHARACTER_DELETE_CANCEL_WritesGoldenBytes()
        {
            var p = new CHARACTER_DELETE_CANCEL(150001);
            AssertWrites(6, b => p.Serialize(b), p.WireSize, new byte[] { 0x2B, 0x08, 0xF1, 0x49, 0x02, 0x00 });
        }

        // ---- CHARACTER_SLOT_MOVE (0x08D4, 8), saída, FR-12 ----

        [Test, Ignore("pending T1.10")]
        public void CHARACTER_SLOT_MOVE_WritesGoldenBytes()
        {
            var p = new CHARACTER_SLOT_MOVE(2, 5);
            AssertWrites(8, b => p.Serialize(b), p.WireSize, new byte[] { 0xD4, 0x08, 0x02, 0x00, 0x05, 0x00, 0x00, 0x00 });
        }
    }
}
