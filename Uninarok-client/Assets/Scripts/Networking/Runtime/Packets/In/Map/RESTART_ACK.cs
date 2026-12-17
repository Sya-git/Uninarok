using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Map server to client, 0x00B3 (ZC_RESTART_ACK), 3 bytes. Tipo 1 é a autorização para voltar à seleção de personagem
    /// (SPEC-0024 FR-3). Não há recusa por este pacote: a recusa vem em DISCONNECT_ACK.
    /// </summary>
    [InPacket(PacketIds.RESTART_ACK, Size)]
    public readonly struct RESTART_ACK
    {
        public const int Size = 3;

        public readonly byte Type;

        public RESTART_ACK(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Type = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
