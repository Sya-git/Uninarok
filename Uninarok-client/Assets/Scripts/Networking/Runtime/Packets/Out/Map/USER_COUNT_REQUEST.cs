using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para o servidor de mapa, 0x00C1 (CZ_REQ_USER_COUNT), 2 bytes. Pede o número de jogadores online, só o cabeçalho (SPEC-0022 FR-18).</summary>
    [OutPacket(PacketIds.USER_COUNT_REQUEST, Size)]
    public readonly struct USER_COUNT_REQUEST : IOutgoingPacket
    {
        public const int Size = 2;

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.USER_COUNT_REQUEST);
        }
    }
}
