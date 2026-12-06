using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0117 (ZC_NOTIFY_GROUNDSKILL), 18 bytes. Uma skill de chão é usada numa célula
    /// (SPEC-0015 FR-8, FR-10, plan S9).
    /// </summary>
    [InPacket(PacketIds.SKILL_GROUND, Size)]
    public readonly struct SKILL_GROUND
    {
        public const int Size = 18;

        public readonly ushort SkillId;
        public readonly uint SourceId;
        public readonly short Level;
        public readonly short X;
        public readonly short Y;
        /// <summary>Tick do servidor.</summary>
        public readonly uint Tick;

        public SKILL_GROUND(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            SkillId = r.ReadUInt16();
            SourceId = r.ReadUInt32();
            Level = r.ReadInt16();
            X = r.ReadInt16();
            Y = r.ReadInt16();
            Tick = r.ReadUInt32();
            r.EnsureConsumed();
        }
    }
}
