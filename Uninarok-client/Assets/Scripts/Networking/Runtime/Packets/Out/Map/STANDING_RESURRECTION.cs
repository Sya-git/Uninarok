using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Client to map server, 0x0292 (CZ_STANDING_RESURRECTION), 2 bytes, sem campos. Levanta o personagem morto no lugar e
    /// consome um item de ressurreição (SPEC-0024 FR-7).
    /// </summary>
    [OutPacket(PacketIds.STANDING_RESURRECTION, Size)]
    public readonly struct STANDING_RESURRECTION : IOutgoingPacket
    {
        public const int Size = 2;

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.STANDING_RESURRECTION);
        }
    }
}
