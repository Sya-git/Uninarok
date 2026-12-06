using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x043D (ZC_SKILL_POSTDELAY), 8 bytes. Recarga de uma skill do próprio personagem
    /// (SPEC-0015 FR-9, plan S12, D10).
    /// </summary>
    [InPacket(PacketIds.SKILL_COOLDOWN, Size)]
    public readonly struct SKILL_COOLDOWN
    {
        public const int Size = 8;

        public readonly ushort SkillId;
        /// <summary>Duração da recarga em ms.</summary>
        public readonly uint DelayMs;

        public SKILL_COOLDOWN(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            SkillId = r.ReadUInt16();
            DelayMs = r.ReadUInt32();
            r.EnsureConsumed();
        }
    }
}
