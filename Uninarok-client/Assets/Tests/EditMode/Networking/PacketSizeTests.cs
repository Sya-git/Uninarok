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

        [Test, Ignore("pending T1.5")]
        public void PinStatePackets_DeclareTheirSizes()
        {
            AssertDeclared<PINCODE_MAKESTATE>(0x08BB, 8);
            AssertDeclared<PINCODE_EDITSTATE>(0x08BF, 8);
            AssertDeclared<PINCODE_LOGINSTATE3>(0x0AE9, 13);
        }

        [Test, Ignore("pending T1.6")]
        public void PinRequestPackets_DeclareTheirSizes()
        {
            AssertDeclared<PINCODE_CHECK>(0x08B8, 10);
            AssertDeclared<PINCODE_SETNEW>(0x08BA, 10);
            AssertDeclared<PINCODE_CHANGE>(0x08BE, 14);
            AssertDeclared<PINCODE_WINDOW_REQUEST>(0x08C5, 6);
        }

        [Test, Ignore("pending T1.7")]
        public void DeleteAnswerPackets_DeclareTheirSizes()
        {
            AssertDeclared<CHARACTER_DELETE_RESERVED>(0x0828, 14);
            AssertDeclared<CHARACTER_DELETE_ACCEPTED>(0x082A, 10);
            AssertDeclared<CHARACTER_DELETE_CANCELLED>(0x082C, 10);
        }

        [Test, Ignore("pending T1.8")]
        public void DeleteRequestPackets_DeclareTheirSizes()
        {
            AssertDeclared<CHARACTER_DELETE_RESERVE>(0x0827, 6);
            AssertDeclared<CHARACTER_DELETE_ACCEPT>(0x0829, 12);
            AssertDeclared<CHARACTER_DELETE_CANCEL>(0x082B, 6);
        }

        [Test, Ignore("pending T1.9")]
        public void RefuseLoginR2_DeclaresItsSize() => AssertDeclared<REFUSE_LOGIN_R2>(0x083E, 26);

        [Test, Ignore("pending T1.10")]
        public void SlotMovePackets_DeclareTheirSizes()
        {
            AssertDeclared<CHARACTER_SLOT_MOVED>(0x0B70, -1);
            AssertDeclared<CHARACTER_SLOT_MOVE>(0x08D4, 8);
        }

        [Test, Ignore("pending T1.12")]
        public void CharacterPageData_DeclaresItsSize() => AssertDeclared<CHARACTER_PAGE_DATA>(0x0B72, -1);
    }
}
