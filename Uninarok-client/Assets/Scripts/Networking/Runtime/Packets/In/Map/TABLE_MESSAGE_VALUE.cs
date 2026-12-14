using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x07E2 (ZC_MSG_VALUE), 8 bytes. Mensagem da tabela com um número para o <c>%d</c> (SPEC-0022 FR-13).</summary>
    [InPacket(PacketIds.TABLE_MESSAGE_VALUE, Size)]
    public readonly struct TABLE_MESSAGE_VALUE
    {
        public const int Size = 8;

        /// <summary>Índice da linha na tabela de mensagens, base 0.</summary>
        public readonly ushort MessageId;
        public readonly int Value;

        public TABLE_MESSAGE_VALUE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            MessageId = r.ReadUInt16();
            Value = r.ReadInt32();
            r.EnsureConsumed();
        }
    }
}
