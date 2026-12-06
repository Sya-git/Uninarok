using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x07E1 (ZC_SKILLINFO_UPDATE2), 15 bytes. Nível, SP, alcance e bits de alvo de uma
    /// skill já conhecida; o registro de <see cref="SKILL_LIST"/> sem o nome (SPEC-0015 FR-1, plan S2).
    /// </summary>
    [InPacket(PacketIds.SKILL_UPDATE, Size)]
    public readonly struct SKILL_UPDATE
    {
        public const int Size = 15;

        public readonly ushort Id;
        public readonly int Inf;
        public readonly ushort Level;
        public readonly ushort Sp;
        public readonly ushort Range;
        public readonly byte UpFlag;

        public SKILL_UPDATE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Id = r.ReadUInt16();
            Inf = r.ReadInt32();
            Level = r.ReadUInt16();
            Sp = r.ReadUInt16();
            Range = r.ReadUInt16();
            UpFlag = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
