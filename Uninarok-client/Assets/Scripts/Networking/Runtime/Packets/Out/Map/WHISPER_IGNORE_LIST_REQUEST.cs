using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para o servidor de mapa, 0x00D3 (CZ_REQ_WHISPER_LIST), 2 bytes. Pede os nomes bloqueados (SPEC-0022 FR-12).</summary>
    [OutPacket(PacketIds.WHISPER_IGNORE_LIST_REQUEST, Size)]
    public readonly struct WHISPER_IGNORE_LIST_REQUEST : IOutgoingPacket
    {
        public const int Size = 2;

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.WHISPER_IGNORE_LIST_REQUEST);
        }
    }
}
