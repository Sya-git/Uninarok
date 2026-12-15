using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x00D2 (ZC_SETTING_WHISPER_STATE), 4 bytes. Resposta a <c>WHISPER_IGNORE_ALL</c> (SPEC-0022 FR-12).</summary>
    [InPacket(PacketIds.WHISPER_IGNORE_ALL_ACK, Size)]
    public readonly struct WHISPER_IGNORE_ALL_ACK
    {
        public const int Size = 4;

        /// <summary>0 bloquear todos (/exall), 1 liberar todos (/inall).</summary>
        public readonly byte Type;
        /// <summary>0 sucesso, 1 falha.</summary>
        public readonly byte Result;

        public WHISPER_IGNORE_ALL_ACK(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Type = r.ReadByte();
            Result = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
