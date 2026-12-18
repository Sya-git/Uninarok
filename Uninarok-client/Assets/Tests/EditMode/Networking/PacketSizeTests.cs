using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Packets.In.Character;
using Uninarok.Networking.Packets.In.Login;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Character;
using Uninarok.Networking.Packets.Out.Map;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Tests
{
    // SPEC-0001 FR-18: a wrong declared size desynchronizes the whole stream, so every registered packet is checked
    // against the Hercules table (plan 4.8, 6). Passes trivially while no packet is registered.
    public class PacketSizeTests
    {
        private struct Declared
        {
            public Type Type;
            public bool Incoming;
            public ushort Id;
            public int Size;
        }

        // The assembly that holds the packet structs (WireText lives in the same assembly).
        private static IEnumerable<Declared> AllPackets()
        {
            foreach (Type t in typeof(WireText).Assembly.GetTypes())
            {
                var inAttr = t.GetCustomAttribute<InPacketAttribute>();
                if (inAttr != null) yield return new Declared { Type = t, Incoming = true, Id = inAttr.Id, Size = inAttr.Size };
                var outAttr = t.GetCustomAttribute<OutPacketAttribute>();
                if (outAttr != null) yield return new Declared { Type = t, Incoming = false, Id = outAttr.Id, Size = outAttr.Size };
            }
        }

        [Test]
        public void EveryDeclaredSize_EqualsTheHerculesTable()
        {
            foreach (var p in AllPackets())
                Assert.AreEqual(HerculesPacketTable.Instance.GetLength(p.Id), p.Size,
                    $"{p.Type.Name} (0x{p.Id:X4}) declares size {p.Size}, the Hercules table says {HerculesPacketTable.Instance.GetLength(p.Id)}");
        }

        [Test]
        public void EveryPacketId_IsPresentInTheTable()
        {
            foreach (var p in AllPackets())
                Assert.AreNotEqual(-2, HerculesPacketTable.Instance.GetLength(p.Id), $"{p.Type.Name} uses unknown ID 0x{p.Id:X4}");
        }

        [Test]
        public void EveryPacket_HasAConstSize_ThatMatchesItsAttribute()
        {
            foreach (var p in AllPackets())
            {
                FieldInfo size = p.Type.GetField("Size", BindingFlags.Public | BindingFlags.Static);
                Assert.IsNotNull(size, $"{p.Type.Name} must declare 'public const int Size'");
                Assert.IsTrue(size.IsLiteral, $"{p.Type.Name}.Size must be a const");
                Assert.AreEqual(p.Size, (int)size.GetRawConstantValue(), $"{p.Type.Name}.Size differs from its attribute");
            }
        }

        [Test]
        public void IdsAreUnique_PerDirection()
        {
            foreach (var direction in new[] { true, false })
            {
                var dupes = AllPackets().Where(p => p.Incoming == direction).GroupBy(p => p.Id).Where(g => g.Count() > 1).ToList();
                Assert.IsEmpty(dupes, "duplicate IDs: " + string.Join(", ", dupes.Select(g => $"0x{g.Key:X4}")));
            }
        }

        [Test]
        public void EveryPacket_IsAReadonlyStruct()
        {
            foreach (var p in AllPackets())
            {
                Assert.IsTrue(p.Type.IsValueType, $"{p.Type.Name} must be a struct");
                Assert.IsTrue(p.Type.GetCustomAttributes().Any(a => a.GetType().FullName == "System.Runtime.CompilerServices.IsReadOnlyAttribute"),
                    $"{p.Type.Name} must be a readonly struct");
            }
        }

        [Test]
        public void EveryOutgoingPacket_ImplementsIOutgoingPacket()
        {
            foreach (var p in AllPackets().Where(x => !x.Incoming))
                Assert.IsTrue(typeof(IOutgoingPacket).IsAssignableFrom(p.Type), $"{p.Type.Name} must implement IOutgoingPacket");
        }

        // SPEC-0020 FR-6: pacotes de barra de atalhos (plan 4.1, 6).
        [Test]
        public void HotkeyPackets_DeclareTheirSizes()
        {
            Assert.AreEqual(271, HOTKEY_LIST.Size);
            Assert.AreEqual(13, HOTKEY_CHANGE.Size);
        }

        // SPEC-0023 (plan 4.2): o atributo e a constante Size são lidos por reflexão, pois os structs só os ganham na implementação.
        private static void AssertDeclared<T>(ushort id, int size) where T : struct
        {
            var declared = AllPackets().Where(p => p.Type == typeof(T)).ToList();
            Assert.AreEqual(1, declared.Count, $"{typeof(T).Name} must be registered with a single packet attribute");
            Assert.AreEqual(id, declared[0].Id, $"{typeof(T).Name} ID");
            Assert.AreEqual(size, declared[0].Size, $"{typeof(T).Name} size");
            Assert.AreEqual(size, HerculesPacketTable.Instance.GetLength(id), $"{typeof(T).Name} differs from the Hercules table");
        }

        [Test]
        public void PinStatePackets_DeclareTheirSizes()
        {
            AssertDeclared<PINCODE_MAKESTATE>(0x08BB, 8);
            AssertDeclared<PINCODE_EDITSTATE>(0x08BF, 8);
            AssertDeclared<PINCODE_LOGINSTATE3>(0x0AE9, 13);
        }

        [Test]
        public void PinRequestPackets_DeclareTheirSizes()
        {
            AssertDeclared<PINCODE_CHECK>(0x08B8, 10);
            AssertDeclared<PINCODE_SETNEW>(0x08BA, 10);
            AssertDeclared<PINCODE_CHANGE>(0x08BE, 14);
            AssertDeclared<PINCODE_WINDOW_REQUEST>(0x08C5, 6);
        }

        [Test]
        public void DeleteAnswerPackets_DeclareTheirSizes()
        {
            AssertDeclared<CHARACTER_DELETE_RESERVED>(0x0828, 14);
            AssertDeclared<CHARACTER_DELETE_ACCEPTED>(0x082A, 10);
            AssertDeclared<CHARACTER_DELETE_CANCELLED>(0x082C, 10);
        }

        [Test]
        public void DeleteRequestPackets_DeclareTheirSizes()
        {
            AssertDeclared<CHARACTER_DELETE_RESERVE>(0x0827, 6);
            AssertDeclared<CHARACTER_DELETE_ACCEPT>(0x0829, 12);
            AssertDeclared<CHARACTER_DELETE_CANCEL>(0x082B, 6);
        }

        [Test]
        public void RefuseLoginR2_DeclaresItsSize() => AssertDeclared<REFUSE_LOGIN_R2>(0x083E, 26);

        [Test]
        public void SlotMovePackets_DeclareTheirSizes()
        {
            AssertDeclared<CHARACTER_SLOT_MOVED>(0x0B70, -1);
            AssertDeclared<CHARACTER_SLOT_MOVE>(0x08D4, 8);
        }

        [Test]
        public void CharacterPageData_DeclaresItsSize() => AssertDeclared<CHARACTER_PAGE_DATA>(0x0B72, -1);

        // SPEC-0026 (plano 4.1): pacotes do inventário, achados pelo ID para compilar antes dos structs.
        private static void AssertDeclaredById(int id, int size, bool incoming)
        {
            var declared = AllPackets().Where(p => p.Id == id && p.Incoming == incoming).ToList();
            Assert.AreEqual(1, declared.Count, $"0x{id:X4} must have exactly one packet struct");
            Assert.AreEqual(size, declared[0].Size, $"0x{id:X4} size");
            Assert.AreEqual(size, HerculesPacketTable.Instance.GetLength((ushort)id), $"0x{id:X4} differs from the Hercules table");
        }

        // Só a tabela: o struct ARROW_EQUIP (SPEC-0027) é conferido em EquipmentResultPackets_DeclareTheirSizes.
        [Test]
        public void EquipArrow_IsFourBytesInTheTable() => Assert.AreEqual(4, HerculesPacketTable.Instance.GetLength(0x013C));

        [TestCase(0x0B08, -1)]
        [TestCase(0x0B0B, 4)]
        public void InventoryListBoundaryPackets_DeclareTheirSizes(int id, int size) => AssertDeclaredById(id, size, true);

        [TestCase(0x0147, 39)]
        [TestCase(0x0177, -1)]
        [TestCase(0x0179, 5)]
        [TestCase(0x01C8, 15)]
        [TestCase(0x07FA, 8)]
        [TestCase(0x0908, 5)]
        [TestCase(0x0999, 11)]
        [TestCase(0x099A, 9)]
        [TestCase(0x0ADE, 6)]
        [TestCase(0x0B18, 4)]
        public void InventoryResultPackets_DeclareTheirSizes(int id, int size) => AssertDeclaredById(id, size, true);

        [TestCase(0x0178, 4)]
        [TestCase(0x0439, 8)]
        [TestCase(0x0907, 5)]
        [TestCase(0x0998, 8)]
        [TestCase(0x0A35, 4)]
        public void InventoryRequestPackets_DeclareTheirSizes(int id, int size) => AssertDeclaredById(id, size, false);

        // SPEC-0022 (plano 4.1, T1.1): pacotes de chat, achados pelo ID para compilar antes dos structs.
        [TestCase(0x008D, -1)]
        [TestCase(0x009A, -1)]
        [TestCase(0x01C3, -1)]
        [TestCase(0x02C1, -1)]
        [TestCase(0x0ADB, -1)]
        public void ChatTalkPackets_DeclareTheirSizes(int id, int size) => AssertDeclaredById(id, size, true);

        [TestCase(0x00C0, 7, true)]
        [TestCase(0x00C2, 6, true)]
        [TestCase(0x00BF, 3, false)]
        [TestCase(0x00C1, 2, false)]
        public void EmoteAndUserCountPackets_DeclareTheirSizes(int id, int size, bool incoming) => AssertDeclaredById(id, size, incoming);

        [TestCase(0x09DE, -1, true)]
        [TestCase(0x09DF, 7, true)]
        [TestCase(0x00D1, 4, true)]
        [TestCase(0x00D2, 4, true)]
        [TestCase(0x00D4, -1, true)]
        [TestCase(0x0096, -1, false)]
        [TestCase(0x00CF, 27, false)]
        [TestCase(0x00D0, 3, false)]
        [TestCase(0x00D3, 2, false)]
        public void WhisperPackets_DeclareTheirSizes(int id, int size, bool incoming) => AssertDeclaredById(id, size, incoming);

        [TestCase(0x00D6, 3, true)]
        [TestCase(0x00DA, 3, true)]
        [TestCase(0x00D7, -1, true)]
        [TestCase(0x00D8, 6, true)]
        [TestCase(0x00DF, -1, true)]
        [TestCase(0x00DB, -1, true)]
        [TestCase(0x00DC, 28, true)]
        [TestCase(0x00DD, 29, true)]
        [TestCase(0x00E1, 30, true)]
        [TestCase(0x00D5, -1, false)]
        [TestCase(0x00DE, -1, false)]
        [TestCase(0x00D9, 14, false)]
        [TestCase(0x00E0, 30, false)]
        [TestCase(0x00E2, 26, false)]
        [TestCase(0x00E3, 2, false)]
        public void RoomPackets_DeclareTheirSizes(int id, int size, bool incoming) => AssertDeclaredById(id, size, incoming);

        [TestCase(0x0291, 4)]
        [TestCase(0x07E2, 8)]
        [TestCase(0x07E6, 8)]
        [TestCase(0x02C2, -1)]
        [TestCase(0x0A6F, -1)]
        [TestCase(0x09CD, 8)]
        public void TableMessagePackets_DeclareTheirSizes(int id, int size) => AssertDeclaredById(id, size, true);

        // SPEC-0027 (plano 4.1, T1.1): pacotes das janelas de equipamento e atributos.
        [Test]
        public void EquipmentRequestPackets_DeclareTheirSizes()
        {
            AssertDeclared<UNEQUIP_ITEM>(0x00AB, 4);
            AssertDeclared<STATUS_UP>(0x00BB, 5);
            AssertDeclared<CONFIG_SET>(0x02D8, 10);
        }

        [Test]
        public void StatusInitial_DeclaresItsSize() => AssertDeclared<STATUS_INITIAL>(0x00BD, 44);

        [Test]
        public void EquipmentResultPackets_DeclareTheirSizes()
        {
            AssertDeclared<STATUS_UP_ACK>(0x00BC, 6);
            AssertDeclared<STATUS_COST>(0x00BE, 5);
            AssertDeclared<ARROW_EQUIP>(0x013C, 4);
            AssertDeclared<STATUS_VALUE>(0x0141, 14);
            AssertDeclared<CONFIG_NOTIFY>(0x02DA, 3);
        }

        // SPEC-0031 FR-2, FR-3, FR-4 (plano 4.1, T1.1): pacotes de entrada do grupo, achados pelo ID.
        [TestCase(0x0AE4, 89)]
        [TestCase(0x0AE5, -1)]
        public void PartyMemberPackets_DeclareTheirSizes(int id, int size) => AssertDeclaredById(id, size, true);

        // SPEC-0031 FR-2, FR-3, FR-6, FR-7, FR-12 (plano 4.1, T1.5): pedidos do grupo, achados pelo ID.
        [TestCase(0x01E8, 28)]
        [TestCase(0x02C4, 26)]
        [TestCase(0x02C7, 7)]
        [TestCase(0x0100, 2)]
        [TestCase(0x0103, 30)]
        [TestCase(0x07D7, 8)]
        [TestCase(0x07DA, 6)]
        [TestCase(0x0108, -1)]
        public void PartyRequestPackets_DeclareTheirSizes(int id, int size) => AssertDeclaredById(id, size, false);

        // SPEC-0031 FR-8, FR-10 (plano 4.1, T1.7): pacotes de amizade, achados pelo ID.
        [TestCase(0x0201, -1)]
        [TestCase(0x0206, 35)]
        [TestCase(0x0207, 34)]
        [TestCase(0x0209, 36)]
        [TestCase(0x020A, 10)]
        public void FriendPackets_DeclareTheirSizes(int id, int size) => AssertDeclaredById(id, size, true);

        [TestCase(0x0202, 26)]
        [TestCase(0x0203, 10)]
        [TestCase(0x0208, 14)]
        public void FriendRequestPackets_DeclareTheirSizes(int id, int size) => AssertDeclaredById(id, size, false);

        // SPEC-0031 FR-18, FR-19 (plano 4.1, T9.1): classe, nível e morte de um membro, achados pelo ID.
        [TestCase(0x0ABD, 10)]
        [TestCase(0x0AB2, 7)]
        public void PartyMemberStatePackets_DeclareTheirSizes(int id, int size) => AssertDeclaredById(id, size, true);

        // SPEC-0029 FR-1, FR-2, FR-3, FR-6, FR-8 (plano 4.1, T1.1): pacotes da loja de NPC. O tamanho vem da tabela do Hercules.
        [Test, Ignore("pending T1.2")]
        public void NpcShopPackets_DeclareTheirSizes()
        {
            AssertDeclared<NPC_BUY_LIST>(0x0B77, -1);
            AssertDeclared<NPC_SELL_LIST>(0x00C7, -1);
            AssertDeclared<NPC_BUY_RESULT>(0x00CA, 3);
            AssertDeclared<NPC_SELL_RESULT>(0x00CB, 3);
            AssertDeclared<NPC_SHOP_CHOICE>(0x00C5, 7);
            AssertDeclared<NPC_BUY_REQUEST>(0x00C8, -1);
            AssertDeclared<NPC_SELL_REQUEST>(0x00C9, -1);
        }
    }
}
