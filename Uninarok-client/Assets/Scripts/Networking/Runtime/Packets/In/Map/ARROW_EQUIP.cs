using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para o cliente, 0x013C, 4 bytes. A munição vestida (SPEC-0027 FR-2).</summary>
    [InPacket(PacketIds.ARROW_EQUIP, Size)]
    public readonly struct ARROW_EQUIP
    {
        public const int Size = 4;

        public readonly ushort Index;

        public ARROW_EQUIP(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Index = r.ReadUInt16();
            r.EnsureConsumed();
        }
    }
}
