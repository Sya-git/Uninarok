using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Client to map server, 0x018A (CZ_REQ_DISCONNECT), 4 bytes. Pede para sair do jogo (Type 0). O servidor responde com
    /// DISCONNECT_ACK (0x018B); recusa por luta recente ou por esconder-se (SPEC-0024 FR-4, FR-5).
    /// </summary>
    [OutPacket(PacketIds.QUIT_GAME, Size)]
    public readonly struct QUIT_GAME : IOutgoingPacket
    {
        public const int Size = 4;

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.QUIT_GAME);
            w.WriteUInt16(0);                                // Type.W = 0: sair do jogo
        }
    }
}
