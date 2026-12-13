using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using NUnit.Framework;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Tests
{
    // SPEC-0026 FR-4, FR-5, FR-6, FR-10, FR-13, FR-15 a FR-17 (plano 4.1 e 6, T1.1): pacotes de entrada do inventário, com os
    // layouts conferidos no fonte do Hercules. Escritos antes do código: os structs são achados pelo ID e os campos pelo nome
    // (o da tabela 4.1, em PascalCase), para compilar sem os tipos novos. O payload começa depois do ID e, nos pacotes de
    // tamanho variável, depois do tamanho.
    public partial class PacketDecodeTests
    {
        static Type IncomingType(int id)
        {
            Type type = typeof(WireText).Assembly.GetTypes().SingleOrDefault(t => t.GetCustomAttribute<InPacketAttribute>()?.Id == id);
            Assert.IsNotNull(type, $"nenhum pacote de entrada registrado com o ID 0x{id:X4}");
            return type;
        }

        // O construtor recebe ReadOnlySpan<byte>, que a reflexão não passa: o IL converte o array e constrói o struct.
        static object Decode(int id, byte[] payload)
        {
            Type type = IncomingType(id);
            ConstructorInfo ctor = type.GetConstructor(new[] { typeof(ReadOnlySpan<byte>) });
            var method = new DynamicMethod("Decode_" + type.Name, typeof(object), new[] { typeof(byte[]) }, typeof(PacketDecodeTests).Module, true);
            ILGenerator il = method.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Call, typeof(ReadOnlySpan<byte>).GetMethod("op_Implicit", new[] { typeof(byte[]) }));
            il.Emit(OpCodes.Newobj, ctor);
            il.Emit(OpCodes.Box, type);
            il.Emit(OpCodes.Ret);
            return ((Func<byte[], object>)method.CreateDelegate(typeof(Func<byte[], object>)))(payload);
        }

        static object Member(object target, string name)
        {
            Type type = target.GetType();
            FieldInfo field = type.GetField(name);
            if (field != null) return field.GetValue(target);
            PropertyInfo property = type.GetProperty(name);
            Assert.IsNotNull(property, $"{type.Name} sem o campo {name}");
            return property.GetValue(target);
        }

        static object Record(object packet, int index) => ((Array)Member(packet, "Items")).GetValue(index);

        static uint[] CardsOf(object target)
        {
            object cards = Member(target, "Cards");
            PropertyInfo indexer = cards.GetType().GetProperty("Item");
            Assert.IsNotNull(indexer, "ItemCards sem indexador");
            Type key = indexer.GetIndexParameters()[0].ParameterType;
            return Enumerable.Range(0, 4)
                .Select(i => (uint)indexer.GetValue(cards, new[] { Convert.ChangeType(i, key) })).ToArray();
        }

        // Pacote fixo: o payload tem o tamanho do fio menos o ID; um byte a menos ou a mais é recusado.
        static void AssertRejectsWrongLengths(int id, int wireSize)
        {
            Assert.Throws<PacketFormatException>(() => Decode(id, new byte[wireSize - 3]));
            Assert.Throws<PacketFormatException>(() => Decode(id, new byte[wireSize - 1]));
        }

        // Quatro cartas 4001, 4002, 4003 e 4004.
        const string FourCards = "A10F0000" + "A20F0000" + "A30F0000" + "A40F0000";
        static readonly uint[] FourCardIds = { 4001, 4002, 4003, 4004 };

        // ---- listas do inventário (FR-4, FR-5, FR-6, FR-13) ----

        // Registro de 34 bytes: índice, item, tipo, quantidade, local, cartas, validade e flags.
        static string NormalRecord(string index, string location, string flags) =>
            index + "F5010000" + "00" + "1400" + location + FourCards + "00000000" + flags;

        [Test]
        [Ignore("pending T1.2")]
        public void INVENTORY_LIST_NORMAL_Decodes_LocationCardsAndFlags()
        {
            var p = Decode(0x0B09, Hex("00" + NormalRecord("0200", "00800000", "01") + NormalRecord("0300", "00000000", "02")));
            object first = Record(p, 0), second = Record(p, 1);
            Assert.AreEqual(2, Member(first, "Index"));
            Assert.AreEqual(20, Member(first, "Amount"));
            Assert.AreEqual(0x8000u, Member(first, "Location"));
            CollectionAssert.AreEqual(FourCardIds, CardsOf(first));
            Assert.AreEqual(true, Member(first, "Identified"), "bit 0");
            Assert.AreEqual(false, Member(first, "Favorite"));
            Assert.AreEqual(3, Member(second, "Index"));
            Assert.AreEqual(false, Member(second, "Identified"));
            Assert.AreEqual(true, Member(second, "Favorite"), "bit 1");
        }

        // Registro de 68 bytes: índice, item, tipo, local, vestido, cartas, validade, vínculo, visual, opções, refino, grau e flags.
        static string EquipRecord(string index, string refine, string flags) =>
            index + "B1040000" + "05" + "02000000" + "00000000" + FourCards + "00000000" + "0000" + "0000"
            + "00" + new string('0', 50) + refine + "00" + flags;

        [Test]
        [Ignore("pending T1.2")]
        public void INVENTORY_LIST_EQUIP_Decodes_CardsRefineAndFlags()
        {
            var p = Decode(0x0B39, Hex("00" + EquipRecord("0300", "07", "01") + EquipRecord("0400", "00", "02") + EquipRecord("0500", "00", "04")));
            object identified = Record(p, 0), damaged = Record(p, 1), favorite = Record(p, 2);
            Assert.AreEqual(3, Member(identified, "Index"));
            Assert.AreEqual(7, Member(identified, "Refine"));
            CollectionAssert.AreEqual(FourCardIds, CardsOf(identified));
            Assert.AreEqual((true, false, false), (Member(identified, "Identified"), Member(identified, "Damaged"), Member(identified, "Favorite")), "bit 0");
            Assert.AreEqual((false, true, false), (Member(damaged, "Identified"), Member(damaged, "Damaged"), Member(damaged, "Favorite")), "bit 1");
            Assert.AreEqual((false, false, true), (Member(favorite, "Identified"), Member(favorite, "Damaged"), Member(favorite, "Favorite")), "bit 2");
        }

        // Payload de 0x0B41: índice, quantidade, item, identificado, danificado (9), cartas (10), local (26) e favorito (63).
        static byte[] Pickup(byte damaged, string cards, string location, byte favorite)
        {
            var payload = new byte[68];
            Hex("0400" + "0100" + "B1040000" + "01").CopyTo(payload, 0);
            payload[9] = damaged;
            Hex(cards).CopyTo(payload, 10);
            Hex(location).CopyTo(payload, 26);
            payload[63] = favorite;
            return payload;
        }

        [Test]
        [Ignore("pending T1.2")]
        public void ITEM_PICKUP_ACK_Decodes_DamagedCardsLocationAndFavorite()
        {
            var p = Decode(0x0B41, Pickup(1, FourCards, "02000000", 1));
            Assert.AreEqual(true, Member(p, "Damaged"));
            CollectionAssert.AreEqual(FourCardIds, CardsOf(p));
            Assert.AreEqual(2u, Member(p, "Location"));
            Assert.AreEqual(true, Member(p, "Favorite"));

            var plain = Decode(0x0B41, Pickup(0, FourCards, "00000000", 0));
            Assert.AreEqual((false, false), (Member(plain, "Damaged"), Member(plain, "Favorite")));
        }

        // Os 16 bits baixos da primeira carta marcam item forjado, criado ou de pet.
        [TestCase("FF000000", true)]
        [TestCase("FE000000", true)]
        [TestCase("00FF0000", true)]
        [TestCase("FF000100", true)]
        [TestCase("A10F0000", false)]
        [Ignore("pending T1.2")]
        public void ItemCards_Special_FollowsTheFirstCard(string card0, bool special)
        {
            var p = Decode(0x0B41, Pickup(0, card0 + new string('0', 24), "00000000", 0));
            Assert.AreEqual(special, Member(Member(p, "Cards"), "Special"));
        }

        [Test]
        [Ignore("pending T1.2")]
        public void INVENTORY_START_Decodes_TheTypeAndSkipsTheName()
        {
            Assert.AreEqual(0, Member(Decode(0x0B08, Hex("00" + "496E76656E746F727900")), "InvType"));
            Assert.AreEqual(1, Member(Decode(0x0B08, Hex("01")), "InvType"));
            Assert.Throws<PacketFormatException>(() => Decode(0x0B08, new byte[0]));
        }

        [Test]
        [Ignore("pending T1.2")]
        public void INVENTORY_END_Decodes_TypeAndFlag()
        {
            var p = Decode(0x0B0B, Hex("01" + "02"));
            Assert.AreEqual(1, Member(p, "InvType"));
            Assert.AreEqual(2, Member(p, "Flag"));
            AssertRejectsWrongLengths(0x0B0B, 4);
        }

        // ---- limites do inventário (FR-17) ----

        [Test]
        [Ignore("pending T1.3")]
        public void INVENTORY_EXPANSION_INFO_Decodes()
        {
            Assert.AreEqual(100, Member(Decode(0x0B18, Hex("6400")), "Expansion"));
            AssertRejectsWrongLengths(0x0B18, 4);
        }

        [Test]
        [Ignore("pending T1.3")]
        public void OVERWEIGHT_PERCENT_INFO_Decodes()
        {
            Assert.AreEqual(70u, Member(Decode(0x0ADE, Hex("46000000")), "Percent"));
            AssertRejectsWrongLengths(0x0ADE, 6);
        }

        // ---- uso, remoção, favorito e equipamento (FR-6, FR-10, FR-13) ----

        [Test]
        [Ignore("pending T1.3")]
        public void USE_ITEM_ACK_Decodes()
        {
            // índice 5, item 501, conta 2000000, restam 19, sucesso
            var p = Decode(0x01C8, Hex("0500" + "F5010000" + "80841E00" + "1300" + "01"));
            Assert.AreEqual(5, Member(p, "Index"));
            Assert.AreEqual(501u, Member(p, "ItemId"));
            Assert.AreEqual(2000000u, Member(p, "AccountId"));
            Assert.AreEqual(19, Member(p, "Amount"));
            Assert.AreEqual(1, Member(p, "Result"));
            AssertRejectsWrongLengths(0x01C8, 15);
        }

        [Test]
        [Ignore("pending T1.3")]
        public void ITEM_DELETE_Decodes()
        {
            var p = Decode(0x07FA, Hex("0100" + "0500" + "0200"));
            Assert.AreEqual(1, Member(p, "Reason"));
            Assert.AreEqual(5, Member(p, "Index"));
            Assert.AreEqual(2, Member(p, "Amount"));
            AssertRejectsWrongLengths(0x07FA, 8);
        }

        [Test]
        [Ignore("pending T1.3")]
        public void ITEM_FAVORITE_ACK_Decodes()
        {
            var p = Decode(0x0908, Hex("0500" + "01"));
            Assert.AreEqual(5, Member(p, "Index"));
            Assert.AreEqual(1, Member(p, "Type"));
            AssertRejectsWrongLengths(0x0908, 5);
        }

        [Test]
        [Ignore("pending T1.3")]
        public void EQUIP_ITEM_ACK_Decodes()
        {
            // índice 4, local 0x200000, visual 12, resultado 0 (sucesso)
            var p = Decode(0x0999, Hex("0400" + "00002000" + "0C00" + "00"));
            Assert.AreEqual(4, Member(p, "Index"));
            Assert.AreEqual(0x200000u, Member(p, "Location"));
            Assert.AreEqual(12, Member(p, "ViewSprite"));
            Assert.AreEqual(0, Member(p, "Result"));
            AssertRejectsWrongLengths(0x0999, 11);
        }

        [Test]
        [Ignore("pending T1.3")]
        public void UNEQUIP_ITEM_ACK_Decodes()
        {
            var p = Decode(0x099A, Hex("0400" + "00002000" + "01"));
            Assert.AreEqual(4, Member(p, "Index"));
            Assert.AreEqual(0x200000u, Member(p, "Location"));
            Assert.AreEqual(1, Member(p, "Result"));
            AssertRejectsWrongLengths(0x099A, 9);
        }

        // ---- identificação (FR-15, FR-16) ----

        [Test]
        [Ignore("pending T1.3")]
        public void IDENTIFY_ACK_Decodes()
        {
            var p = Decode(0x0179, Hex("0400" + "00"));
            Assert.AreEqual(4, Member(p, "Index"));
            Assert.AreEqual(0, Member(p, "Result"));
            // Resposta do cancelamento no Hercules: índice 0xFFFF e resultado 1.
            var cancelled = Decode(0x0179, Hex("FFFF" + "01"));
            Assert.AreEqual(0xFFFF, Member(cancelled, "Index"));
            Assert.AreEqual(1, Member(cancelled, "Result"));
            AssertRejectsWrongLengths(0x0179, 5);
        }

        [Test]
        [Ignore("pending T1.3")]
        public void ITEM_SKILL_Decodes_IdTypeAndLevel()
        {
            // skill 40, tipo 4 (no próprio), nível 1; SP, alcance, nome e o byte final com lixo, para serem pulados
            var p = Decode(0x0147, Hex("2800" + "04000000" + "0100" + "0A00" + "0900" + new string('4', 48) + "01"));
            Assert.AreEqual(40, Member(p, "SkillId"));
            Assert.AreEqual(4u, Member(p, "Type"));
            Assert.AreEqual(1, Member(p, "Level"));
            AssertRejectsWrongLengths(0x0147, 39);
        }

        [Test]
        [Ignore("pending T1.3")]
        public void IDENTIFY_LIST_Decodes_TheIndicesInOrder()
        {
            var p = Decode(0x0177, Hex("0700" + "0200" + "C900"));
            CollectionAssert.AreEqual(new ushort[] { 7, 2, 201 }, (ushort[])Member(p, "Indices"));
            Assert.AreEqual(0, ((ushort[])Member(Decode(0x0177, new byte[0]), "Indices")).Length);
            Assert.Throws<PacketFormatException>(() => Decode(0x0177, new byte[3]));
        }
    }
}
