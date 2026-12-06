using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x010E (ZC_SKILLINFO_UPDATE), 11 bytes. Resposta de <c>UPGRADE_SKILL</c> (0x0112):
    /// o novo nível de uma skill, sem os bits de alvo (SPEC-0015 FR-3, plan S15).
    /// </summary>
    [InPacket(PacketIds.SKILL_LEVEL_UP, Size)]
    public readonly struct SKILL_LEVEL_UP
    {
        public const int Size = 11;

        public readonly ushort Id;
        public readonly ushort Level;
        public readonly ushort Sp;
        public readonly ushort Range;
        public readonly byte UpFlag;

        public SKILL_LEVEL_UP(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Id = r.ReadUInt16();
            Level = r.ReadUInt16();
            Sp = r.ReadUInt16();
            Range = r.ReadUInt16();
            UpFlag = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
