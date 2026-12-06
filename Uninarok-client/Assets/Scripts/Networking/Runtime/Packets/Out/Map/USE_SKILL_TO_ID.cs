using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para o servidor de mapa, 0x0438 (CZ_USE_SKILL), 10 bytes. Usa uma skill numa unidade, ou em si mesmo (SPEC-0015 FR-2).</summary>
    [OutPacket(PacketIds.USE_SKILL_TO_ID, Size)]
    public readonly struct USE_SKILL_TO_ID : IOutgoingPacket
    {
        public const int Size = 10;

        public readonly ushort Level;
        public readonly ushort SkillId;
        /// <summary>O próprio ID numa skill de si mesmo.</summary>
        public readonly uint TargetId;

        public USE_SKILL_TO_ID(ushort level, ushort skillId, uint targetId)
        {
            Level = level;
            SkillId = skillId;
            TargetId = targetId;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.USE_SKILL_TO_ID);
            w.WriteUInt16(Level);
            w.WriteUInt16(SkillId);
            w.WriteUInt32(TargetId);
        }
    }
}
