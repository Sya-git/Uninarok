using System;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0AE5 (ZC_GROUP_LIST), variável. Lista completa do grupo: nome e uma entrada de
    /// 54 bytes por membro (SPEC-0031 FR-2, FR-3, FR-4). Pacote frio: aloca o array e as strings. Um resto que não fecha
    /// uma entrada é ignorado com aviso (plano 4.1).
    /// </summary>
    [InPacket(PacketIds.PARTY_LIST, Size)]
    public readonly struct PARTY_LIST
    {
        public const int Size = -1;
        public const int RecordSize = 54;
        private const int NameBytes = 24, MapBytes = 16;

        public readonly struct Member
        {
            public readonly uint AccountId, CharId;
            public readonly string Name;
            /// <summary>Como no fio, com ".gat".</summary>
            public readonly string Map;
            public readonly bool Leader, Online;
            public readonly ushort Class, Level;

            internal Member(ref PacketReader r)
            {
                AccountId = r.ReadUInt32();
                CharId = r.ReadUInt32();
                Name = WireText.ReadString(r.ReadSpan(NameBytes));
                Map = WireText.ReadString(r.ReadSpan(MapBytes));
                Leader = r.ReadByte() == 0;     // no fio: 0 = líder
                Online = r.ReadByte() == 0;     // no fio: 1 = offline
                Class = r.ReadUInt16();
                Level = r.ReadUInt16();
            }
        }

        public readonly string PartyName;
        public readonly Member[] Members;

        public PARTY_LIST(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            PartyName = WireText.ReadString(r.ReadSpan(NameBytes));
            Members = new Member[r.Remaining / RecordSize];
            for (int i = 0; i < Members.Length; i++) Members[i] = new Member(ref r);
            if (r.Remaining != 0)
            {
                NetLog.Warn($"PARTY_LIST: {r.Remaining} byte(s) finais ignorados (entrada de {RecordSize} bytes)");
                r.Skip(r.Remaining);
            }
            r.EnsureConsumed();
        }
    }
}
