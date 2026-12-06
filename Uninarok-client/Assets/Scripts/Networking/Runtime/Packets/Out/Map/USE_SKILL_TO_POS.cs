using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para o servidor de mapa, 0x0366 (CZ_USE_SKILL_TOGROUND), 10 bytes. Usa uma skill de chão numa célula (SPEC-0015 FR-2).</summary>
    [OutPacket(PacketIds.USE_SKILL_TO_POS, Size)]
    public readonly struct USE_SKILL_TO_POS : IOutgoingPacket
    {
        public const int Size = 10;

        public readonly ushort Level;
        public readonly ushort SkillId;
        public readonly ushort X;
        public readonly ushort Y;

        public USE_SKILL_TO_POS(ushort level, ushort skillId, ushort x, ushort y)
        {
            Level = level;
            SkillId = skillId;
            X = x;
            Y = y;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.USE_SKILL_TO_POS);
            w.WriteUInt16(Level);
            w.WriteUInt16(SkillId);
            w.WriteUInt16(X);
            w.WriteUInt16(Y);
        }
    }
}
