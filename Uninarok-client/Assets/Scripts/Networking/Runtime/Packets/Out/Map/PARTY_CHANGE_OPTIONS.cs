using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para o servidor de mapa, 0x07D7 (CZ_GROUPINFO_CHANGE_V2), 8 bytes.
    /// Muda as regras do grupo; só o líder (SPEC-0031 FR-7).
    /// </summary>
    [OutPacket(PacketIds.PARTY_CHANGE_OPTIONS, Size)]
    public readonly struct PARTY_CHANGE_OPTIONS : IOutgoingPacket
    {
        public const int Size = 8;

        /// <summary>Divisão de EXP: 0 cada um, 1 igual.</summary>
        public readonly uint Exp;
        /// <summary>Coleta de itens: 0 cada um, 1 grupo.</summary>
        public readonly byte Pickup;
        /// <summary>Divisão de itens: 0 individual, 1 compartilhada.</summary>
        public readonly byte Share;

        public PARTY_CHANGE_OPTIONS(uint exp, byte pickup, byte share)
        {
            Exp = exp;
            Pickup = pickup;
            Share = share;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.PARTY_CHANGE_OPTIONS);
            w.WriteUInt32(Exp);
            w.WriteByte(Pickup);
            w.WriteByte(Share);
        }
    }
}
