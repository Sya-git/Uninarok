using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets.Out.Map;
using Uninarok.Networking.Text;
using UnityEngine.TestTools.Constraints;

namespace Uninarok.Networking.Tests
{
    // SPEC-0001 FR-6 (no allocation), FR-8 (non-blocking, ordered, never partial); plan 4.4.
    public class OutgoingTests
    {
        private LoopbackServer _server;
        private CollectingSink _sink;

        [SetUp]
        public void SetUp()
        {
            _server = new LoopbackServer();
            _sink = new CollectingSink();
        }

        [TearDown]
        public void TearDown() => _server.Dispose();

        private TcpConnection Connect()
            => TcpConnection.ConnectAsync("127.0.0.1", _server.Port, ConnectionRole.Map, _sink, CancellationToken.None).GetAwaiter().GetResult();

        // 8 bytes: sequence number and its bitwise complement, so any torn or shifted packet is detectable.
        private readonly struct SeqPacket : IOutgoingPacket
        {
            private readonly uint _seq;
            public SeqPacket(uint seq) { _seq = seq; }
            public int WireSize => 8;
            public void Serialize(Span<byte> d)
            {
                uint inv = ~_seq;
                d[0] = (byte)_seq; d[1] = (byte)(_seq >> 8); d[2] = (byte)(_seq >> 16); d[3] = (byte)(_seq >> 24);
                d[4] = (byte)inv; d[5] = (byte)(inv >> 8); d[6] = (byte)(inv >> 16); d[7] = (byte)(inv >> 24);
            }
        }

        // 12 bytes: sender id, per-sender sequence, six filler bytes equal to the sender id, and a check byte.
        private readonly struct ThreadPacket : IOutgoingPacket
        {
            private readonly byte _sender;
            private readonly uint _seq;
            public ThreadPacket(byte sender, uint seq) { _sender = sender; _seq = seq; }
            public int WireSize => 12;
            public void Serialize(Span<byte> d)
            {
                d[0] = _sender;
                d[1] = (byte)_seq; d[2] = (byte)(_seq >> 8); d[3] = (byte)(_seq >> 16); d[4] = (byte)(_seq >> 24);
                for (int i = 5; i < 11; i++) d[i] = _sender;
                d[11] = (byte)(_sender ^ 0x5A);
            }
        }

        private readonly struct ThrowingPacket : IOutgoingPacket
        {
            public int WireSize => 4;
            public void Serialize(Span<byte> destination)
            {
                destination[0] = 0xDE; destination[1] = 0xAD;     // partial garbage must not reach the wire
                throw new InvalidOperationException("serialize failed");
            }
        }

        private readonly struct BigPacket : IOutgoingPacket
        {
            private readonly int _size;
            public BigPacket(int size) { _size = size; }
            public int WireSize => _size;
            public void Serialize(Span<byte> destination) { destination.Clear(); }
        }

        [Test]
        public void TenThousandSends_ArriveCompleteAndInOrder()
        {
            using var conn = Connect();
            using var peer = _server.Accept();
            const int count = 10_000;
            for (uint i = 0; i < count; i++) Assert.IsTrue(conn.Send(new SeqPacket(i)));

            var bytes = LoopbackServer.ReadExactly(peer, count * 8, 10_000);
            for (uint i = 0; i < count; i++)
            {
                uint seq = BitConverter.ToUInt32(bytes, (int)i * 8);
                uint inv = BitConverter.ToUInt32(bytes, (int)i * 8 + 4);
                Assert.AreEqual(i, seq, $"packet {i} out of order");
                Assert.AreEqual(~seq, inv, $"packet {i} torn");
            }
        }

        [Test]
        public void FourConcurrentSenders_ProduceNoPartialOrInterleavedPackets()
        {
            using var conn = Connect();
            using var peer = _server.Accept();
            const int perThread = 2_000;
            var threads = new List<Thread>();
            for (byte t = 1; t <= 4; t++)
            {
                byte id = t;
                var th = new Thread(() =>
                {
                    for (uint i = 0; i < perThread; i++) conn.Send(new ThreadPacket(id, i));
                });
                threads.Add(th);
            }
            foreach (var th in threads) th.Start();
            foreach (var th in threads) th.Join();

            var bytes = LoopbackServer.ReadExactly(peer, 4 * perThread * 12, 10_000);
            var next = new uint[5];
            for (int off = 0; off < bytes.Length; off += 12)
            {
                byte sender = bytes[off];
                Assert.That(sender, NUnit.Framework.Is.InRange((byte)1, (byte)4), $"bad sender id at offset {off}");
                for (int i = 5; i < 11; i++) Assert.AreEqual(sender, bytes[off + i], $"interleaved bytes at offset {off}");
                Assert.AreEqual((byte)(sender ^ 0x5A), bytes[off + 11], $"bad check byte at offset {off}");
                uint seq = BitConverter.ToUInt32(bytes, off + 1);
                Assert.AreEqual(next[sender], seq, $"sender {sender} out of order at offset {off}");
                next[sender]++;
            }
            for (int t = 1; t <= 4; t++) Assert.AreEqual((uint)perThread, next[t]);
        }

        [Test]
        public void Send_OfAFixedPacket_AllocatesNothing_AfterWarmUp()
        {
            using var conn = Connect();
            using var peer = _server.Accept();
            var packet = new SeqPacket(1);
            for (int i = 0; i < 20; i++) conn.Send(in packet);                // warm-up (JIT, first signal)
            LoopbackServer.ReadExactly(peer, 20 * 8);

            Assert.That(() => { conn.Send(in packet); }, UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
        }

        // SPEC-0020 FR-6 (plan 6): bytes de referência de HOTKEY_CHANGE.
        [Test]
        public void HOTKEY_CHANGE_WritesGoldenBytes()
        {
            var p = new HOTKEY_CHANGE(1, 37, new HotkeyEntry(HotkeyEntry.TypeSkill, 5, 3));
            var buf = new byte[p.WireSize];
            p.Serialize(buf);
            Assert.AreEqual(13, p.WireSize);
            Assert.AreEqual(new byte[]
            {
                0x21, 0x0B,         // id 0x0B21
                0x01, 0x00,         // tab 1
                0x25, 0x00,         // index 37
                0x01,               // tipo 1 (skill)
                0x05, 0x00, 0x00, 0x00, // id 5
                0x03, 0x00,         // nível 3
            }, buf);
        }

        // SPEC-0026 (plano 4.1 e 6, T1.1): o struct é achado pelo ID e construído por reflexão, para compilar antes dele.
        // Os argumentos seguem a ordem dos campos na tabela 4.1.
        private static byte[] SerializedById(int id, params object[] args)
        {
            Type type = typeof(WireText).Assembly.GetTypes().SingleOrDefault(t => t.GetCustomAttribute<OutPacketAttribute>()?.Id == id);
            Assert.IsNotNull(type, $"nenhum pacote de saída registrado com o ID 0x{id:X4}");
            IOutgoingPacket packet;
            if (args.Length == 0)
            {
                // Struct sem campos não declara construtor.
                packet = (IOutgoingPacket)Activator.CreateInstance(type);
            }
            else
            {
                ConstructorInfo ctor = type.GetConstructors().Single(c => c.GetParameters().Length == args.Length);
                object[] values = ctor.GetParameters().Select((p, i) => Convert.ChangeType(args[i], p.ParameterType)).ToArray();
                packet = (IOutgoingPacket)ctor.Invoke(values);
            }
            var buf = new byte[packet.WireSize];
            packet.Serialize(buf);
            return buf;
        }

        [Test]
        public void USE_ITEM_WritesGoldenBytes() // FR-10: índice 5, conta 2000000
            => Assert.AreEqual(new byte[] { 0x39, 0x04, 0x05, 0x00, 0x80, 0x84, 0x1E, 0x00 }, SerializedById(0x0439, 5, 2000000));

        [Test]
        public void IDENTIFY_SELECT_WritesGoldenBytes() // FR-16: -1 cancela
        {
            Assert.AreEqual(new byte[] { 0x78, 0x01, 0x03, 0x00 }, SerializedById(0x0178, 3));
            Assert.AreEqual(new byte[] { 0x78, 0x01, 0xFF, 0xFF }, SerializedById(0x0178, -1));
        }

        [Test]
        public void MOVE_ITEM_FAVORITE_WritesGoldenBytes() // FR-13: tipo 0 favorita, 1 volta ao normal
        {
            Assert.AreEqual(new byte[] { 0x07, 0x09, 0x05, 0x00, 0x00 }, SerializedById(0x0907, 5, 0));
            Assert.AreEqual(new byte[] { 0x07, 0x09, 0x05, 0x00, 0x01 }, SerializedById(0x0907, 5, 1));
        }

        [Test]
        public void EQUIP_ITEM_WritesGoldenBytes() // FR-10: índice 4, local 0x200000
            => Assert.AreEqual(new byte[] { 0x98, 0x09, 0x04, 0x00, 0x00, 0x00, 0x20, 0x00 }, SerializedById(0x0998, 4, 0x200000));

        [Test]
        public void ONECLICK_IDENTIFY_WritesGoldenBytes() // FR-15
            => Assert.AreEqual(new byte[] { 0x35, 0x0A, 0x07, 0x00 }, SerializedById(0x0A35, 7));

        // SPEC-0022 (plano 4.1 e 6, T1.1): pacotes de chat. Texto em Windows-1252; os layouts são os do Hercules.

        // Campo de largura fixa completado com zeros.
        private static byte[] Field(int bytes, params byte[] text)
        {
            Array.Resize(ref text, bytes);
            return text;
        }

        private static byte[] Wire(params byte[][] parts) => parts.SelectMany(b => b).ToArray();

        private static byte[] Head(params byte[] bytes) => bytes;

        private static readonly byte[] JoseBytes = { 0x4A, 0x6F, 0x73, 0xE9 };       // "José"
        private static readonly byte[] AcaoBytes = { 0x61, 0xE7, 0xE3, 0x6F };       // "ação"

        private static byte[] Serialized(IOutgoingPacket packet)
        {
            var buf = new byte[packet.WireSize];
            packet.Serialize(buf);
            return buf;
        }

        [Test]
        public void GLOBAL_CHAT_WritesAccentsAsWindows1252_AndTheNul() // FR-3, FR-8
            => Assert.AreEqual(Wire(Head(0xF3, 0x00, 0x10, 0x00), JoseBytes, Head(0x20, 0x3A, 0x20), AcaoBytes, Head(0x00)),
                Serialized(new GLOBAL_CHAT("José", "ação")));

        [Test]
        public void GLOBAL_CHAT_MapsTheHighRange_AndWritesQuestionMarkOutsideWindows1252()
        {
            byte[] bytes = Serialized(new GLOBAL_CHAT("A", "€Ω"));
            Assert.AreEqual(new byte[] { 0x80, 0x3F, 0x00 }, bytes.Skip(8).ToArray());
        }

        [Test]
        public void GLOBAL_CHAT_CutsAccentedTextAt254_AndKeepsTheNul()
        {
            byte[] bytes = Serialized(new GLOBAL_CHAT("A", new string('ã', 400)));
            Assert.AreEqual(259, bytes.Length);
            Assert.AreEqual((0x03, 0x01), ((int)bytes[2], (int)bytes[3]));
            Assert.AreEqual((0xE3, 0x00), ((int)bytes[257], (int)bytes[258]));
        }

        [Test]
        public void EMOTION_REQUEST_WritesGoldenBytes() // FR-20
            => Assert.AreEqual(new byte[] { 0xBF, 0x00, 0x21 }, SerializedById(0x00BF, 33));

        [Test]
        public void USER_COUNT_REQUEST_WritesGoldenBytes() // FR-18
            => Assert.AreEqual(new byte[] { 0xC1, 0x00 }, SerializedById(0x00C1));

        [Test]
        public void WHISPER_SEND_WritesNameFieldAndAccentedText() // FR-10
            => Assert.AreEqual(Wire(Head(0x96, 0x00, 0x21, 0x00), Field(24, JoseBytes), AcaoBytes, Head(0x00)),
                SerializedById(0x0096, "José", "ação"));

        [Test]
        public void WHISPER_SEND_CutsTheNameAt23AndTheTextAt254()
        {
            byte[] bytes = SerializedById(0x0096, new string('n', 30), new string('ã', 400));
            Assert.AreEqual(4 + 24 + 254 + 1, bytes.Length);
            Assert.AreEqual((0x1B, 0x01), ((int)bytes[2], (int)bytes[3]));
            Assert.AreEqual(((int)'n', 0x00), ((int)bytes[26], (int)bytes[27]), "nome");
            Assert.AreEqual((0xE3, 0x00), ((int)bytes[281], (int)bytes[282]), "texto");
        }

        [Test]
        public void WHISPER_IGNORE_Packets_WriteGoldenBytes() // FR-12: tipo 0 bloqueia, 1 libera
        {
            Assert.AreEqual(Wire(Head(0xCF, 0x00), Field(24, JoseBytes), Head(0x00)), SerializedById(0x00CF, "José", 0));
            Assert.AreEqual(Wire(Head(0xCF, 0x00), Field(24, JoseBytes), Head(0x01)), SerializedById(0x00CF, "José", 1));
            Assert.AreEqual(new byte[] { 0xD0, 0x00, 0x00 }, SerializedById(0x00D0, 0));
            Assert.AreEqual(new byte[] { 0xD0, 0x00, 0x01 }, SerializedById(0x00D0, 1));
            Assert.AreEqual(new byte[] { 0xD3, 0x00 }, SerializedById(0x00D3));
        }

        // Limite, tipo, senha de 8 bytes e título sem NUL (FR-23, FR-27).
        [TestCase(0x00D5)]
        [TestCase(0x00DE)]
        public void ROOM_CreateAndChange_WriteGoldenBytes(int id)
        {
            Assert.AreEqual(Wire(Head((byte)id, 0x00, 0x13, 0x00, 0x14, 0x00, 0x01), Field(8), AcaoBytes),
                SerializedById(id, 20, 1, "", "ação"));
            Assert.AreEqual(Wire(Head((byte)id, 0x00, 0x13, 0x00, 0x02, 0x00, 0x00), Field(8, JoseBytes), AcaoBytes),
                SerializedById(id, 2, 0, "José", "ação"));
        }

        [TestCase(0x00D5)]
        [TestCase(0x00DE)]
        public void ROOM_CreateAndChange_KeepEightPasswordChars_AndCutTheTitleAt36(int id)
        {
            byte[] bytes = SerializedById(id, 20, 0, "123456789", new string('ç', 50));
            Assert.AreEqual(15 + 36, bytes.Length);
            Assert.AreEqual(51, bytes[2]);
            Assert.AreEqual(System.Text.Encoding.ASCII.GetBytes("12345678"), bytes.Skip(7).Take(8).ToArray(), "senha sem NUL");
            Assert.AreEqual(Enumerable.Repeat((byte)0xE7, 36).ToArray(), bytes.Skip(15).ToArray(), "título");
        }

        [Test]
        public void ROOM_JOIN_WritesChatIdAndPassword() // FR-25
        {
            Assert.AreEqual(Wire(Head(0xD9, 0x00, 0x07, 0x00, 0x00, 0x00), Field(8, JoseBytes)), SerializedById(0x00D9, 7, "José"));
            Assert.AreEqual(Wire(Head(0xD9, 0x00, 0x07, 0x00, 0x00, 0x00), System.Text.Encoding.ASCII.GetBytes("12345678")),
                SerializedById(0x00D9, 7, "12345678"));
        }

        [Test]
        public void ROOM_OwnerKickAndLeave_WriteGoldenBytes() // FR-26, FR-27: o papel pedido é 0 (dono)
        {
            Assert.AreEqual(Wire(Head(0xE0, 0x00, 0x00, 0x00, 0x00, 0x00), Field(24, JoseBytes)), SerializedById(0x00E0, "José"));
            Assert.AreEqual(Wire(Head(0xE2, 0x00), Field(24, JoseBytes)), SerializedById(0x00E2, "José"));
            Assert.AreEqual(new byte[] { 0xE3, 0x00 }, SerializedById(0x00E3));
        }

        // Par substituto e NUL no meio: o comprimento declarado tem de bater com o que é escrito (FR-23).
        [Test]
        public void ROOM_CREATE_DeclaresTheLengthItWrites_WithSurrogatesAndEmbeddedNul()
        {
            byte[] bytes = SerializedById(0x00D5, 2, 1, "", "a\uD83D\uDE00b\0c");
            Assert.AreEqual(18, bytes.Length);
            Assert.AreEqual(18, bytes[2]);
            Assert.AreEqual(new byte[] { (byte)'a', (byte)'?', (byte)'b' }, bytes.Skip(15).ToArray());
            Assert.AreEqual(new byte[8], bytes.Skip(7).Take(8).ToArray(), "senha vazia vira zeros");
        }

        // SPEC-0027 (plano 4.1, T1.1): pedidos das janelas de equipamento e atributos.
        [Test]
        public void UNEQUIP_ITEM_WritesGoldenBytes() // FR-6: índice 5
            => Assert.AreEqual(new byte[] { 0xAB, 0x00, 0x05, 0x00 }, Serialized(new UNEQUIP_ITEM(5)));

        [Test]
        public void STATUS_UP_WritesGoldenBytes() // FR-8: SP_STR (13), 1 ponto
            => Assert.AreEqual(new byte[] { 0xBB, 0x00, 0x0D, 0x00, 0x01 }, Serialized(new STATUS_UP(13, 1)));

        [Test]
        public void CONFIG_SET_WritesGoldenBytes() // FR-10: tipo 0 (Exibir Equip), valor 1
            => Assert.AreEqual(new byte[] { 0xD8, 0x02, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00 },
                Serialized(new CONFIG_SET(0, 1)));

        // SPEC-0031 (plano 4.1, T1.5): pedidos do grupo. Os argumentos seguem a ordem dos campos na tabela 4.1.

        [Test]
        public void PARTY_Create_WritesNameAndItemRules() // FR-2: coleta e divisão, nesta ordem
        {
            Assert.AreEqual(Wire(Head(0xE8, 0x01), Field(24, JoseBytes), Head(0x01, 0x00)), SerializedById(0x01E8, "José", 1, 0));
            Assert.AreEqual(Wire(Head(0xE8, 0x01), Field(24, JoseBytes), Head(0x00, 0x01)), SerializedById(0x01E8, "José", 0, 1));
        }

        [TestCase(0x01E8)]
        [TestCase(0x02C4)]
        public void PARTY_CreateAndInvite_CutTheNameAt23(int id) // FR-2, FR-3
        {
            object[] args = id == 0x01E8 ? new object[] { new string('n', 30), 0, 0 } : new object[] { new string('n', 30) };
            byte[] bytes = SerializedById(id, args);
            Assert.AreEqual(Field(24, Enumerable.Repeat((byte)'n', 23).ToArray()), bytes.Skip(2).Take(24).ToArray());
        }

        [Test]
        public void PARTY_InviteByName_WritesGoldenBytes() // FR-3
            => Assert.AreEqual(Wire(Head(0xC4, 0x02), Field(24, JoseBytes)), SerializedById(0x02C4, "José"));

        [Test]
        public void PARTY_InviteReply_WritesPartyIdAndAnswer() // FR-3: 1 aceita, 0 recusa
        {
            Assert.AreEqual(new byte[] { 0xC7, 0x02, 0x04, 0x03, 0x02, 0x01, 0x01 }, SerializedById(0x02C7, 0x01020304, 1));
            Assert.AreEqual(new byte[] { 0xC7, 0x02, 0x04, 0x03, 0x02, 0x01, 0x00 }, SerializedById(0x02C7, 0x01020304, 0));
        }

        [Test]
        public void PARTY_Leave_WritesOnlyTheId() // FR-6
            => Assert.AreEqual(new byte[] { 0x00, 0x01 }, SerializedById(0x0100));

        [Test]
        public void PARTY_Expel_WritesAccountAndName() // FR-6: conta 2000000
            => Assert.AreEqual(Wire(Head(0x03, 0x01, 0x80, 0x84, 0x1E, 0x00), Field(24, JoseBytes)),
                SerializedById(0x0103, 2000000, "José"));

        [Test]
        public void PARTY_ChangeOptions_WritesExpPickupAndShare() // FR-7
        {
            Assert.AreEqual(new byte[] { 0xD7, 0x07, 0x01, 0x00, 0x00, 0x00, 0x01, 0x00 }, SerializedById(0x07D7, 1, 1, 0));
            Assert.AreEqual(new byte[] { 0xD7, 0x07, 0x00, 0x00, 0x00, 0x00, 0x00, 0x01 }, SerializedById(0x07D7, 0, 0, 1));
        }

        [Test]
        public void PARTY_PassLeadership_WritesAccount() // FR-6
            => Assert.AreEqual(new byte[] { 0xDA, 0x07, 0x80, 0x84, 0x1E, 0x00 }, SerializedById(0x07DA, 2000000));

        [Test]
        public void PARTY_Say_WritesNameTextAndTheNul() // FR-12: "nome : texto\0"
            => Assert.AreEqual(Wire(Head(0x08, 0x01, 0x10, 0x00), JoseBytes, Head(0x20, 0x3A, 0x20), AcaoBytes, Head(0x00)),
                SerializedById(0x0108, "José", "ação"));

        // O Hercules recusa textos a partir de 255 bytes: mesmo corte do GLOBAL_CHAT.
        [Test]
        public void PARTY_Say_CutsTheLineAt254_AndKeepsTheNul() // FR-12
        {
            byte[] bytes = SerializedById(0x0108, "A", new string('ã', 400));
            Assert.AreEqual(4 + 254 + 1, bytes.Length);
            Assert.AreEqual((0x03, 0x01), ((int)bytes[2], (int)bytes[3]));
            Assert.AreEqual((0xE3, 0x00), ((int)bytes[257], (int)bytes[258]));
        }

        // SPEC-0031 (plano 4.1, T1.7): pedidos de amizade. Os argumentos seguem a ordem dos campos na tabela 4.1.

        [Test, Ignore("pending T1.8")]
        public void FRIEND_Add_WritesGoldenBytes() // FR-10
            => Assert.AreEqual(Wire(Head(0x02, 0x02), Field(24, JoseBytes)), SerializedById(0x0202, "José"));

        [Test, Ignore("pending T1.8")]
        public void FRIEND_Add_CutsTheNameAt23() // FR-10
        {
            byte[] bytes = SerializedById(0x0202, new string('n', 30));
            Assert.AreEqual(Field(24, Enumerable.Repeat((byte)'n', 23).ToArray()), bytes.Skip(2).ToArray());
        }

        [Test, Ignore("pending T1.8")]
        public void FRIEND_Remove_WritesAccountAndChar() // FR-8: conta 2000000, personagem 150000
            => Assert.AreEqual(new byte[] { 0x03, 0x02, 0x80, 0x84, 0x1E, 0x00, 0xF0, 0x49, 0x02, 0x00 },
                SerializedById(0x0203, 2000000, 150000));

        [Test, Ignore("pending T1.8")]
        public void FRIEND_Reply_WritesAccountCharAndFourByteResult() // FR-10: 1 aceita, 0 recusa
        {
            Assert.AreEqual(new byte[] { 0x08, 0x02, 0x80, 0x84, 0x1E, 0x00, 0xF0, 0x49, 0x02, 0x00, 0x01, 0x00, 0x00, 0x00 },
                SerializedById(0x0208, 2000000, 150000, 1));
            Assert.AreEqual(new byte[] { 0x08, 0x02, 0x80, 0x84, 0x1E, 0x00, 0xF0, 0x49, 0x02, 0x00, 0x00, 0x00, 0x00, 0x00 },
                SerializedById(0x0208, 2000000, 150000, 0));
        }

        [Test]
        public void ThrowingSerialize_LeavesNoPartialBytes_AndTheConnectionStaysUsable()
        {
            using var conn = Connect();
            using var peer = _server.Accept();
            Assert.Throws<InvalidOperationException>(() => conn.Send(new ThrowingPacket()));
            Assert.IsTrue(conn.Send(new SeqPacket(7)));
            Assert.IsFalse(conn.IsClosed);

            var bytes = LoopbackServer.ReadExactly(peer, 8);
            Assert.AreEqual(7u, BitConverter.ToUInt32(bytes, 0), "the first bytes on the wire are the next good packet");
        }

        [Test]
        public void BacklogOverflow_ClosesWithError_AndSendReturnsFalse()
        {
            using var conn = Connect();
            using var peer = _server.Accept();          // the server never reads, so the backlog builds up
            bool refused = false;
            for (int i = 0; i < 400 && !refused; i++)
                refused = !conn.Send(new BigPacket(64 * 1024));

            Assert.IsTrue(refused, "Send must report failure once the backlog limit is hit");
            Assert.IsTrue(conn.IsClosed);
            Assert.AreEqual(CloseReason.Error, conn.Closure.Reason);
            StringAssert.Contains("backlog", conn.Closure.Message);
            Assert.IsFalse(conn.Send(new SeqPacket(1)), "later sends fail without throwing");
        }

        [Test]
        public void SinglePacketBiggerThanTheBacklogLimit_ClosesWithError()
        {
            using var conn = Connect();
            using var peer = _server.Accept();
            Assert.IsFalse(conn.Send(new BigPacket(2 * 1024 * 1024)));
            Assert.AreEqual(CloseReason.Error, conn.Closure.Reason);
        }

        [Test]
        public void SendBytes_AndSendStruct_KeepCallOrder()
        {
            using var conn = Connect();
            using var peer = _server.Accept();
            Assert.IsTrue(conn.Send(new byte[] { 1, 2 }));
            Assert.IsTrue(conn.Send(new SeqPacket(3)));
            Assert.IsTrue(conn.Send(new byte[] { 9 }));
            var bytes = LoopbackServer.ReadExactly(peer, 2 + 8 + 1);
            Assert.AreEqual(1, bytes[0]);
            Assert.AreEqual(2, bytes[1]);
            Assert.AreEqual(3u, BitConverter.ToUInt32(bytes, 2));
            Assert.AreEqual(9, bytes[10]);
        }
    }
}
