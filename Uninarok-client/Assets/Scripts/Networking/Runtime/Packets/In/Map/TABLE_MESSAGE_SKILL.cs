using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x07E6 (ZC_MSG_SKILL), 8 bytes. Mensagem da tabela prefixada pelo nome de uma skill (SPEC-0022 FR-13).</summary>
    [InPacket(PacketIds.TABLE_MESSAGE_SKILL, Size)]
    public readonly struct TABLE_MESSAGE_SKILL
    {
        public const int Size = 8;

        public readonly ushort SkillId;
        /// <summary>Índice da linha na tabela de mensagens, base 0.</summary>
        public readonly int MessageId;

        public TABLE_MESSAGE_SKILL(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            SkillId = r.ReadUInt16();
            MessageId = r.ReadInt32();
            r.EnsureConsumed();
        }
    }
}
