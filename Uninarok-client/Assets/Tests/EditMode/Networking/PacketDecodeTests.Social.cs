using System.Text.RegularExpressions;
using NUnit.Framework;
using Uninarok.Networking.Core.Wire;
using UnityEngine;
using UnityEngine.TestTools;

namespace Uninarok.Networking.Tests
{
    // SPEC-0031 FR-2, FR-3, FR-4 (plano 4.1, T1.1): pacotes de entrada do grupo. Escritos antes do código: os structs são
    // achados pelo ID e os campos pelo nome (Decode e Member em PacketDecodeTests.Inventory.cs; Fixed, TextOf, ElementsOf,
    // Jose e Ana em PacketDecodeTests.Chat.cs). O payload começa depois do ID e, nos variáveis, depois do tamanho.
    // Nomes de campo esperados: 0x0AE5 tem PartyName e Members; cada membro tem AccountId, CharId, Name, Map, Leader,
    // Online, Class e Level. 0x0AE4 tem esses mesmos campos de membro mais X, Y, PartyName, SharePickup e ShareLoot.
    // Leader e Online são bool (no fio: líder = 0 e offline = 1). Map vem como no fio, com ".gat".
    public partial class PacketDecodeTests
    {
        const string PartyGroup = "47727570" + "6F";                  // "Grupo"
        const string PartyMap = "70726F6E746572612E676174";           // "prontera.gat"
        const string OtherMap = "676566656E2E676174";                 // "gefen.gat"

        // Uma entrada de 54 bytes da lista: AID, CID, name[24], map[16], leader, offline, class, level.
        static string PartyEntry(string aid, string cid, string name, string map, string leader, string offline, string job, string level)
            => aid + cid + Fixed(name, 24) + Fixed(map, 16) + leader + offline + job + level;

        static readonly string PartyLeaderEntry = PartyEntry("80841E00", "F0490200", Jose, PartyMap, "00", "00", "A80F", "6300");
        static readonly string PartyOfflineEntry = PartyEntry("81841E00", "F1490200", Ana, OtherMap, "01", "01", "0700", "3200");

        // ---- 0x0AE5: lista do grupo (variável) ----

        [Test]
        public void PartyList_Decodes_NameAndEveryEntry()
        {
            var payload = Hex(Fixed(PartyGroup, 24) + PartyLeaderEntry + PartyOfflineEntry);
            Assert.AreEqual(24 + 2 * 54, payload.Length);

            var p = Decode(0x0AE5, payload);
            Assert.AreEqual("Grupo", TextOf(p, "PartyName"));
            var members = ElementsOf(p, "Members");
            Assert.AreEqual(2, members.Length);

            AssertPartyMember(members[0], 2000000u, 150000u, "José", "prontera.gat", true, true, 4008, 99);
            AssertPartyMember(members[1], 2000001u, 150001u, "Ana", "gefen.gat", false, false, 7, 50);
        }

        [Test]
        public void PartyList_WithOnlyTheName_HasNoMembers()
        {
            var p = Decode(0x0AE5, Hex(Fixed(PartyGroup, 24)));
            Assert.AreEqual("Grupo", TextOf(p, "PartyName"));
            Assert.IsEmpty(ElementsOf(p, "Members"));

            Assert.Throws<PacketFormatException>(() => Decode(0x0AE5, new byte[23]));
        }

        [Test]
        public void PartyList_IgnoresATrailingPartialEntry_AndWarns()
        {
            var payload = Hex(Fixed(PartyGroup, 24) + PartyLeaderEntry + PartyOfflineEntry.Substring(0, 53 * 2));
            LogAssert.Expect(LogType.Warning, new Regex("."));

            var members = ElementsOf(Decode(0x0AE5, payload), "Members");

            Assert.AreEqual(1, members.Length);
            AssertPartyMember(members[0], 2000000u, 150000u, "José", "prontera.gat", true, true, 4008, 99);
        }

        // ---- 0x0AE4: um membro (89 bytes) ----

        [Test]
        public void PartyMember_Decodes_AllFields()
        {
            var payload = Hex(
                "80841E00" + "F0490200"            // AID, CID
                + "00000000"                        // leader L: 0 = líder
                + "A80F" + "6300"                   // classe, nível
                + "9600" + "C800"                   // x 150, y 200
                + "00"                              // offline
                + Fixed(PartyGroup, 24) + Fixed(Jose, 24) + Fixed(PartyMap, 16)
                + "01" + "00");                     // sharePickup, shareLoot
            Assert.AreEqual(89 - 2, payload.Length);

            var p = Decode(0x0AE4, payload);
            AssertPartyMember(p, 2000000u, 150000u, "José", "prontera.gat", true, true, 4008, 99);
            Assert.AreEqual(150, Member(p, "X"));
            Assert.AreEqual(200, Member(p, "Y"));
            Assert.AreEqual("Grupo", TextOf(p, "PartyName"));
            Assert.AreEqual(true, Member(p, "SharePickup"));
            Assert.AreEqual(false, Member(p, "ShareLoot"));
        }

        [Test]
        public void PartyMember_NotLeaderAndOffline()
        {
            var payload = Hex(
                "81841E00" + "F1490200" + "01000000" + "0700" + "3200" + "0000" + "0000" + "01"
                + Fixed(PartyGroup, 24) + Fixed(Ana, 24) + Fixed(OtherMap, 16)
                + "00" + "01");

            var p = Decode(0x0AE4, payload);
            AssertPartyMember(p, 2000001u, 150001u, "Ana", "gefen.gat", false, false, 7, 50);
            Assert.AreEqual(false, Member(p, "SharePickup"));
            Assert.AreEqual(true, Member(p, "ShareLoot"));

            AssertRejectsWrongLengths(0x0AE4, 89);
        }

        static void AssertPartyMember(object member, uint accountId, uint charId, string name, string map, bool leader,
            bool online, int job, int level)
        {
            Assert.AreEqual(accountId, Member(member, "AccountId"));
            Assert.AreEqual(charId, Member(member, "CharId"));
            Assert.AreEqual(name, TextOf(member, "Name"));
            Assert.AreEqual(map, TextOf(member, "Map"));
            Assert.AreEqual(leader, Member(member, "Leader"));
            Assert.AreEqual(online, Member(member, "Online"));
            Assert.AreEqual(job, Member(member, "Class"));
            Assert.AreEqual(level, Member(member, "Level"));
        }

        // SPEC-0031 FR-2, FR-3, FR-4, FR-6, FR-7, FR-12 (plano 4.1, T1.3): os outros pacotes de entrada do grupo.
        // Nomes de campo esperados: AccountId (AID), PartyId, PartyName, Name, Result, Exp, Hp, MaxHp, Text,
        // PreviousAccountId e NewAccountId (0x07FC). SharePickup e ShareLoot são bool, como no 0x0AE4.

        // ---- 0x00FA: resultado da criação (3 bytes) ----

        [Test, Ignore("pending T1.4")]
        public void PartyCreateResult_Decodes_Result()
        {
            Assert.AreEqual(0, Member(Decode(0x00FA, Hex("00")), "Result"));
            Assert.AreEqual(1, Member(Decode(0x00FA, Hex("01")), "Result")); // nome em uso

            AssertRejectsWrongLengths(0x00FA, 3);
        }

        // ---- 0x02C6: convite (30 bytes) ----

        [Test, Ignore("pending T1.4")]
        public void PartyInvite_Decodes_IdAndName()
        {
            var p = Decode(0x02C6, Hex("39300000" + Fixed(PartyGroup, 24)));
            Assert.AreEqual(12345u, Member(p, "PartyId"));
            Assert.AreEqual("Grupo", TextOf(p, "PartyName"));

            AssertRejectsWrongLengths(0x02C6, 30);
        }

        // ---- 0x02C5: resultado do convite (30 bytes) ----

        [Test, Ignore("pending T1.4")]
        public void PartyInviteResult_Decodes_NameAndFourByteResult()
        {
            var p = Decode(0x02C5, Hex(Fixed(Jose, 24) + "4F070000"));
            Assert.AreEqual("José", TextOf(p, "Name"));
            Assert.AreEqual(1871, Member(p, "Result"));

            AssertRejectsWrongLengths(0x02C5, 30);
        }

        // ---- 0x0105: saída de membro (31 bytes) ----

        [Test, Ignore("pending T1.4")]
        public void PartyMemberLeft_Decodes_AllFields()
        {
            var p = Decode(0x0105, Hex("80841E00" + Fixed(Jose, 24) + "01"));
            Assert.AreEqual(2000000u, Member(p, "AccountId"));
            Assert.AreEqual("José", TextOf(p, "Name"));
            Assert.AreEqual(1, Member(p, "Result")); // expulso

            AssertRejectsWrongLengths(0x0105, 31);
        }

        // ---- 0x0101 e 0x07D8: opções do grupo (6 e 8 bytes) ----

        [Test, Ignore("pending T1.4")]
        public void PartyExpOption_Decodes_Exp()
        {
            Assert.AreEqual(1u, Member(Decode(0x0101, Hex("01000000")), "Exp"));
            Assert.AreEqual(2u, Member(Decode(0x0101, Hex("02000000")), "Exp")); // recusado

            AssertRejectsWrongLengths(0x0101, 6);
        }

        [Test, Ignore("pending T1.4")]
        public void PartyOptions_Decodes_ExpAndItemRules()
        {
            var p = Decode(0x07D8, Hex("01000000" + "01" + "00"));
            Assert.AreEqual(1u, Member(p, "Exp"));
            Assert.AreEqual(true, Member(p, "SharePickup"));
            Assert.AreEqual(false, Member(p, "ShareLoot"));

            p = Decode(0x07D8, Hex("02000000" + "00" + "01"));
            Assert.AreEqual(2u, Member(p, "Exp"));
            Assert.AreEqual(false, Member(p, "SharePickup"));
            Assert.AreEqual(true, Member(p, "ShareLoot"));

            AssertRejectsWrongLengths(0x07D8, 8);
        }

        // ---- 0x080E: HP de um membro (14 bytes) ----

        [Test, Ignore("pending T1.4")]
        public void PartyHp_Decodes_FourByteValues()
        {
            var p = Decode(0x080E, Hex("80841E00" + "70110100" + "A0860100"));
            Assert.AreEqual(2000000u, Member(p, "AccountId"));
            Assert.AreEqual(70000, Member(p, "Hp"));
            Assert.AreEqual(100000, Member(p, "MaxHp"));

            AssertRejectsWrongLengths(0x080E, 14);
        }

        // ---- 0x07FC: novo líder (10 bytes) ----

        [Test, Ignore("pending T1.4")]
        public void PartyLeaderChanged_Decodes_BothAccounts()
        {
            var p = Decode(0x07FC, Hex("80841E00" + "81841E00"));
            Assert.AreEqual(2000000u, Member(p, "PreviousAccountId"));
            Assert.AreEqual(2000001u, Member(p, "NewAccountId"));

            AssertRejectsWrongLengths(0x07FC, 10);
        }

        // ---- 0x0109: chat do grupo (variável) ----

        [Test, Ignore("pending T1.4")]
        public void PartyMessage_Decodes_AccountAndWindows1252Text()
        {
            // "José : ação", com o terminador que o servidor manda.
            var p = Decode(0x0109, Hex("80841E00" + Jose + "203A20" + Acao + "00"));
            Assert.AreEqual(2000000u, Member(p, "AccountId"));
            Assert.AreEqual("José : ação", TextOf(p, "Text"));

            Assert.Throws<PacketFormatException>(() => Decode(0x0109, new byte[3]));
        }
    }
}
