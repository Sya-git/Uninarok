using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x09DF (ZC_ACK_WHISPER02), 7 bytes. Resultado de um <c>WHISPER_SEND</c> (SPEC-0022 FR-10).
    /// Não traz o nome do destinatário.
    /// </summary>
    [InPacket(PacketIds.WHISPER_ACK, Size)]
    public readonly struct WHISPER_ACK
    {
        public const int Size = 7;

        /// <summary>0 enviado, 1 alvo desconectado, 2 o alvo ignora você, 3 o alvo ignora todos.</summary>
        public readonly byte Result;
        /// <summary>ID de conta de quem enviou (o próprio), como o Hercules o preenche.</summary>
        public readonly uint Id;

        public WHISPER_ACK(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Result = r.ReadByte();
            Id = r.ReadUInt32();
            r.EnsureConsumed();
        }
    }
}
