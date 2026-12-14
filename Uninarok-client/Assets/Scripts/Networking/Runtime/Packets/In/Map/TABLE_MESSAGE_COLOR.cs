using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x09CD (ZC_MSG_COLOR), 8 bytes. Mensagem da tabela do cliente, colorida (SPEC-0022 FR-13).</summary>
    [InPacket(PacketIds.TABLE_MESSAGE_COLOR, Size)]
    public readonly struct TABLE_MESSAGE_COLOR
    {
        public const int Size = 8;

        /// <summary>Índice da linha na tabela de mensagens, base 0.</summary>
        public readonly ushort MessageId;
        /// <summary>Cor 0xRRGGBB, já convertida de BGR.</summary>
        public readonly uint Color;

        public TABLE_MESSAGE_COLOR(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            MessageId = r.ReadUInt16();
            Color = WireColor.FromBgr(r.ReadUInt32());
            r.EnsureConsumed();
        }
    }
}
