using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x0291 (ZC_MSG), 4 bytes. Mensagem da tabela do cliente (SPEC-0022 FR-13).</summary>
    [InPacket(PacketIds.TABLE_MESSAGE, Size)]
    public readonly struct TABLE_MESSAGE
    {
        public const int Size = 4;

        /// <summary>Índice da linha na tabela de mensagens, base 0.</summary>
        public readonly ushort MessageId;

        public TABLE_MESSAGE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            MessageId = r.ReadUInt16();
            r.EnsureConsumed();
        }
    }
}
