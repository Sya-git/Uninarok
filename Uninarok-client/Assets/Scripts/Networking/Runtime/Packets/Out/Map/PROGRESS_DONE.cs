using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x02F1 (handler clif_parse_progressbar), 2 bytes: somente cabeçalho. Fim da barra de progresso (SPEC-0028 FR-12).</summary>
    [OutPacket(PacketIds.PROGRESS_DONE, Size)]
    public readonly struct PROGRESS_DONE : IOutgoingPacket
    {
        public const int Size = 2;

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.PROGRESS_DONE);
        }
    }
}
