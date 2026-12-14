using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x00D1 (ZC_SETTING_WHISPER_PC), 4 bytes. Resposta a <c>WHISPER_IGNORE</c> (SPEC-0022 FR-12).</summary>
    [InPacket(PacketIds.WHISPER_IGNORE_ACK, Size)]
    public readonly struct WHISPER_IGNORE_ACK
    {
        public const int Size = 4;

        /// <summary>0 bloquear (/ex), 1 liberar (/in).</summary>
        public readonly byte Type;
        /// <summary>0 sucesso, 1 falha, 2 lista cheia.</summary>
        public readonly byte Result;

        public WHISPER_IGNORE_ACK(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Type = r.ReadByte();
            Result = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
