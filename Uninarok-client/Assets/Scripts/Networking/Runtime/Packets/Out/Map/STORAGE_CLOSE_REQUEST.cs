using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x0193 (handler clif_parse_CloseKafra), 2 bytes: somente cabeçalho. Fecha o armazém (SPEC-0028 FR-11, plano D17).</summary>
    [OutPacket(PacketIds.STORAGE_CLOSE_REQUEST, Size)]
    public readonly struct STORAGE_CLOSE_REQUEST : IOutgoingPacket
    {
        public const int Size = 2;

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.STORAGE_CLOSE_REQUEST);
        }
    }
}
