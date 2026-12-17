using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0AE4 (ZC_ADD_MEMBER_TO_GROUP), 89 bytes. Um membro do grupo, novo ou atualizado,
    /// com as regras de item do grupo (SPEC-0031 FR-2, FR-3, FR-4). Pacote frio: aloca as strings.
    /// </summary>
    [InPacket(PacketIds.PARTY_MEMBER, Size)]
    public readonly struct PARTY_MEMBER
    {
        public const int Size = 89;
        private const int NameBytes = 24, MapBytes = 16;

        public readonly uint AccountId, CharId;
        public readonly bool Leader;
        public readonly ushort Class, Level, X, Y;
        public readonly bool Online;
        public readonly string PartyName, Name;
        /// <summary>Como no fio, com ".gat".</summary>
        public readonly string Map;
        public readonly bool SharePickup, ShareLoot;

        public PARTY_MEMBER(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            AccountId = r.ReadUInt32();
            CharId = r.ReadUInt32();
            Leader = r.ReadUInt32() == 0;   // no fio: 4 bytes, 0 = líder
            Class = r.ReadUInt16();
            Level = r.ReadUInt16();
            X = r.ReadUInt16();
            Y = r.ReadUInt16();
            Online = r.ReadByte() == 0;     // no fio: 1 = offline
            PartyName = WireText.ReadString(r.ReadSpan(NameBytes));
            Name = WireText.ReadString(r.ReadSpan(NameBytes));
            Map = WireText.ReadString(r.ReadSpan(MapBytes));
            SharePickup = r.ReadByte() != 0;
            ShareLoot = r.ReadByte() != 0;
            r.EnsureConsumed();
        }
    }
}
