using System.Collections;
using System.Linq;
using NUnit.Framework;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Packets.In.Map;

namespace Uninarok.Networking.Tests
{
    // SPEC-0022 FR-3, FR-8, FR-10, FR-12 a FR-14, FR-18, FR-20, FR-23 a FR-27 (plano 4.1 e 6, T1.1): pacotes de entrada do
    // chat, com os layouts conferidos no fonte do Hercules (clif.cpp e packets_struct.h). Escritos antes do código: os structs
    // são achados pelo ID e os campos pelo nome (IncomingType, Decode e Member em PacketDecodeTests.Inventory.cs).
    // Nomes de campo esperados: UnitId (quem fala ou mostra o emote), Id (0x09DF), CharId, ChatId, OwnerId, MessageId, SkillId,
    // Text, Title, Name, Names, Members (cada um com Name e Owner), Color (0xRRGGBB, já convertido), Type, Result, Count,
    // Limit, Users, Owner, Kicked, IsAdmin e Value. Textos são comparados por ToString(): string ou FixedString servem.
    public partial class PacketDecodeTests
    {
        static string TextOf(object target, string name) => Member(target, name).ToString();

        static object[] ElementsOf(object target, string name) => ((IEnumerable)Member(target, name)).Cast<object>().ToArray();

        // Campo de texto de largura fixa: os bytes em hexadecimal, completados com zeros.
        static string Fixed(string hexText, int bytes) => hexText.PadRight(bytes * 2, '0');

        // Textos em Windows-1252.
        const string Acao = "61" + "E7" + "E3" + "6F"; // "ação"
        const string Ola = "4F" + "6C" + "E1";         // "Olá"
        const string Jose = "4A" + "6F" + "73" + "E9"; // "José"
        const string Ana = "41" + "6E" + "61";

        // Cor RGB FF8000: como o servidor a manda em BGR e como o comando a escreve (0x01C3).
        const string ColorBgr = "FF800000";
        const string ColorRgb = "0080FF00";
        const uint Orange = 0xFF8000;

        // ---- fala e aviso (FR-8, FR-9, FR-13, FR-14) ----

        [Test]
        [Ignore("pending T1.2")]
        public void OWN_MESSAGE_Decodes_Windows1252()
            => Assert.AreEqual("ação", new OWN_MESSAGE(Hex(Acao + "00")).Text);

        [Test]
        [Ignore("pending T1.3")]
        public void UNIT_MESSAGE_Decodes_UnitAndAccentedText()
        {
            var p = Decode(0x008D, Hex("80841E00" + Acao + "00"));
            Assert.AreEqual(2000000u, Member(p, "UnitId"));
            Assert.AreEqual("ação", TextOf(p, "Text"));
        }

        [TestCase("")]
        [TestCase("626C7565")] // "blue"
        [TestCase("73737373")] // "ssss"
        [TestCase("6D696363")] // "micc"
        [Ignore("pending T1.3")]
        public void BROADCAST_Decodes_TextWithoutTheColorPrefix(string prefix)
        {
            var p = Decode(0x009A, Hex(prefix + Ola + "00"));
            Assert.AreEqual("Olá", TextOf(p, "Text"));
        }

        [TestCase("626C7565")]
        [TestCase("73737373")]
        [TestCase("6D696363")]
        [Ignore("pending T1.3")]
        public void BROADCAST_PrefixChangesTheColor(string prefix)
        {
            object plain = Member(Decode(0x009A, Hex(Ola + "00")), "Color");
            Assert.AreNotEqual(plain, Member(Decode(0x009A, Hex(prefix + Ola + "00")), "Color"));
        }

        [Test]
        [Ignore("pending T1.3")]
        public void BROADCAST_COLOR_Decodes_ColorAsWrittenAndSkipsTheFont()
        {
            // cor, tipo de fonte 400, tamanho 12, alinhamento 0 e posição Y 0
            var p = Decode(0x01C3, Hex(ColorRgb + "9001" + "0C00" + "0000" + "0000" + Acao + "00"));
            Assert.AreEqual(Orange, Member(p, "Color"));
            Assert.AreEqual("ação", TextOf(p, "Text"));
        }

        [Test]
        [Ignore("pending T1.3")]
        public void COLOR_MESSAGE_Decodes_UnitBgrColorAndText()
        {
            var p = Decode(0x02C1, Hex("80841E00" + ColorBgr + Acao + "00"));
            Assert.AreEqual(2000000u, Member(p, "UnitId"));
            Assert.AreEqual(Orange, Member(p, "Color"));
            Assert.AreEqual("ação", TextOf(p, "Text"));
        }

        [Test]
        [Ignore("pending T1.3")]
        public void SERVICE_MESSAGE_Decodes_BgrColorAndText()
        {
            var p = Decode(0x0ADB, Hex(ColorBgr + Acao + "00"));
            Assert.AreEqual(Orange, Member(p, "Color"));
            Assert.AreEqual("ação", TextOf(p, "Text"));
        }

        // ---- emote e usuários (FR-18, FR-20) ----

        [Test]
        [Ignore("pending T1.4")]
        public void EMOTION_Decodes_UnitAndType()
        {
            var p = Decode(0x00C0, Hex("80841E00" + "21"));
            Assert.AreEqual(2000000u, Member(p, "UnitId"));
            Assert.AreEqual(33, Member(p, "Type"));
            AssertRejectsWrongLengths(0x00C0, 7);
        }

        [Test]
        [Ignore("pending T1.4")]
        public void USER_COUNT_Decodes()
        {
            Assert.AreEqual(1234, Member(Decode(0x00C2, Hex("D2040000")), "Count"));
            AssertRejectsWrongLengths(0x00C2, 6);
        }

        // ---- sussurro e ignorados (FR-10, FR-12) ----

        [Test]
        [Ignore("pending T1.5")]
        public void WHISPER_Decodes_CharIdNameAdminAndText()
        {
            var p = Decode(0x09DE, Hex("F1490200" + Fixed(Jose, 24) + "01" + Acao + "00"));
            Assert.AreEqual(150001u, Member(p, "CharId"));
            Assert.AreEqual("José", TextOf(p, "Name"));
            Assert.AreEqual(true, System.Convert.ToBoolean(Member(p, "IsAdmin")));
            Assert.AreEqual("ação", TextOf(p, "Text"));
            Assert.Throws<PacketFormatException>(() => Decode(0x09DE, new byte[28]));
        }

        [Test]
        [Ignore("pending T1.5")]
        public void WHISPER_ACK_Decodes_ResultAndId()
        {
            var p = Decode(0x09DF, Hex("02" + "80841E00"));
            Assert.AreEqual(2, Member(p, "Result"));
            Assert.AreEqual(2000000u, Member(p, "Id"));
            AssertRejectsWrongLengths(0x09DF, 7);
        }

        [TestCase(0x00D1)]
        [TestCase(0x00D2)]
        [Ignore("pending T1.5")]
        public void WHISPER_IGNORE_Acks_DecodeTypeAndResult(int id)
        {
            var p = Decode(id, Hex("01" + "02"));
            Assert.AreEqual(1, Member(p, "Type"));
            Assert.AreEqual(2, Member(p, "Result"));
            AssertRejectsWrongLengths(id, 4);
        }

        [Test]
        [Ignore("pending T1.5")]
        public void WHISPER_IGNORE_LIST_Decodes_TheNames()
        {
            var p = Decode(0x00D4, Hex(Fixed(Jose, 24) + Fixed(Ana, 24)));
            CollectionAssert.AreEqual(new[] { "José", "Ana" }, ElementsOf(p, "Names").Select(n => n.ToString()).ToArray());
            Assert.AreEqual(0, ElementsOf(Decode(0x00D4, new byte[0]), "Names").Length);
            Assert.Throws<PacketFormatException>(() => Decode(0x00D4, new byte[23]));
        }

        // ---- salas (FR-23 a FR-27) ----

        [TestCase(0x00D6)]
        [TestCase(0x00DA)]
        [Ignore("pending T1.6")]
        public void ROOM_Results_Decode(int id)
        {
            Assert.AreEqual(2, Member(Decode(id, Hex("02")), "Result"));
            AssertRejectsWrongLengths(id, 3);
        }

        // Dono, sala, limite 20, ocupação 2, tipo e título sem NUL.
        static byte[] RoomPlate(string type, string titleHex) =>
            Hex("80841E00" + "07000000" + "1400" + "0200" + type + titleHex);

        [TestCase(0x00D7)]
        [TestCase(0x00DF)]
        [Ignore("pending T1.6")]
        public void ROOM_Plates_DecodeTheTitleUpToTheEnd(int id)
        {
            var p = Decode(id, RoomPlate("01", Acao));
            Assert.AreEqual(2000000u, Member(p, "OwnerId"));
            Assert.AreEqual(7u, Member(p, "ChatId"));
            Assert.AreEqual(20, Member(p, "Limit"));
            Assert.AreEqual(2, Member(p, "Users"));
            Assert.AreEqual(1, Member(p, "Type"));
            Assert.AreEqual("ação", TextOf(p, "Title"));

            string full = string.Concat(Enumerable.Repeat("E7", 36));
            Assert.AreEqual(new string('ç', 36), TextOf(Decode(id, RoomPlate("00", full)), "Title"));
            Assert.Throws<PacketFormatException>(() => Decode(id, new byte[12]));
        }

        [Test]
        [Ignore("pending T1.6")]
        public void ROOM_REMOVE_Decodes()
        {
            Assert.AreEqual(7u, Member(Decode(0x00D8, Hex("07000000")), "ChatId"));
            AssertRejectsWrongLengths(0x00D8, 6);
        }

        [Test]
        [Ignore("pending T1.6")]
        public void ROOM_JOINED_Decodes_TwoMembersWithTheOwner()
        {
            // papel 0 é o dono, 1 é membro
            var p = Decode(0x00DB, Hex("07000000" + "00000000" + Fixed(Jose, 24) + "01000000" + Fixed(Ana, 24)));
            Assert.AreEqual(7u, Member(p, "ChatId"));
            object[] members = ElementsOf(p, "Members");
            Assert.AreEqual(2, members.Length);
            Assert.AreEqual(("José", true), (TextOf(members[0], "Name"), (bool)Member(members[0], "Owner")));
            Assert.AreEqual(("Ana", false), (TextOf(members[1], "Name"), (bool)Member(members[1], "Owner")));
        }

        // Sem o chatId inteiro (3) ou com um bloco de membro incompleto ou sobrando.
        [TestCase(3)]
        [TestCase(31)]
        [TestCase(33)]
        [Ignore("pending T1.6")]
        public void ROOM_JOINED_RejectsAnInconsistentLength(int payloadLength)
            => Assert.Throws<PacketFormatException>(() => Decode(0x00DB, new byte[payloadLength]));

        [Test]
        [Ignore("pending T1.6")]
        public void ROOM_MEMBER_ENTRY_Decodes()
        {
            var p = Decode(0x00DC, Hex("0300" + Fixed(Jose, 24)));
            Assert.AreEqual(3, Member(p, "Users"));
            Assert.AreEqual("José", TextOf(p, "Name"));
            AssertRejectsWrongLengths(0x00DC, 28);
        }

        [Test]
        [Ignore("pending T1.6")]
        public void ROOM_MEMBER_EXIT_Decodes_LeftAndKicked()
        {
            var left = Decode(0x00DD, Hex("0100" + Fixed(Jose, 24) + "00"));
            Assert.AreEqual(1, Member(left, "Users"));
            Assert.AreEqual("José", TextOf(left, "Name"));
            Assert.AreEqual(false, System.Convert.ToBoolean(Member(left, "Kicked")));
            var kicked = Decode(0x00DD, Hex("0100" + Fixed(Ana, 24) + "01"));
            Assert.AreEqual(true, System.Convert.ToBoolean(Member(kicked, "Kicked")));
            AssertRejectsWrongLengths(0x00DD, 29);
        }

        [Test]
        [Ignore("pending T1.6")]
        public void ROOM_ROLE_CHANGE_Decodes_OwnerAndMember()
        {
            var owner = Decode(0x00E1, Hex("00000000" + Fixed(Jose, 24)));
            Assert.AreEqual(true, Member(owner, "Owner"));
            Assert.AreEqual("José", TextOf(owner, "Name"));
            Assert.AreEqual(false, Member(Decode(0x00E1, Hex("01000000" + Fixed(Ana, 24))), "Owner"));
            AssertRejectsWrongLengths(0x00E1, 30);
        }

        // ---- mensagens de tabela (FR-13) ----

        [Test]
        [Ignore("pending T1.7")]
        public void TABLE_MESSAGE_Decodes_TheZeroBasedId()
        {
            Assert.AreEqual(0x34, Member(Decode(0x0291, Hex("3400")), "MessageId"));
            AssertRejectsWrongLengths(0x0291, 4);
        }

        [Test]
        [Ignore("pending T1.7")]
        public void TABLE_MESSAGE_VALUE_Decodes()
        {
            var p = Decode(0x07E2, Hex("9702" + "FFFFFFFF"));
            Assert.AreEqual(0x297, Member(p, "MessageId"));
            Assert.AreEqual(-1, Member(p, "Value"));
            AssertRejectsWrongLengths(0x07E2, 8);
        }

        [Test]
        [Ignore("pending T1.7")]
        public void TABLE_MESSAGE_SKILL_Decodes_SkillBeforeTheMessage()
        {
            var p = Decode(0x07E6, Hex("2800" + "27060000"));
            Assert.AreEqual(40, Member(p, "SkillId"));
            Assert.AreEqual(0x627, Member(p, "MessageId"));
            AssertRejectsWrongLengths(0x07E6, 8);
        }

        // O Hercules manda o NUL do texto e mais um.
        [Test]
        [Ignore("pending T1.7")]
        public void TABLE_MESSAGE_TEXT_Decodes()
        {
            var p = Decode(0x02C2, Hex("920D" + Acao + "0000"));
            Assert.AreEqual(0xD92, Member(p, "MessageId"));
            Assert.AreEqual("ação", TextOf(p, "Text"));
        }

        [Test]
        [Ignore("pending T1.7")]
        public void TABLE_MESSAGE_TEXT_COLOR_Decodes_BgrColor()
        {
            var p = Decode(0x0A6F, Hex("920D" + ColorBgr + Acao + "0000"));
            Assert.AreEqual(0xD92, Member(p, "MessageId"));
            Assert.AreEqual(Orange, Member(p, "Color"));
            Assert.AreEqual("ação", TextOf(p, "Text"));
        }

        [Test]
        [Ignore("pending T1.7")]
        public void TABLE_MESSAGE_COLOR_Decodes_BgrColor()
        {
            var p = Decode(0x09CD, Hex("3400" + ColorBgr));
            Assert.AreEqual(0x34, Member(p, "MessageId"));
            Assert.AreEqual(Orange, Member(p, "Color"));
            AssertRejectsWrongLengths(0x09CD, 8);
        }
    }
}
