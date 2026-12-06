using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x09CB (ZC_USE_SKILL), 17 bytes. Uma skill sem dano (suporte, cura, buff) atinge uma
    /// unidade (SPEC-0015 FR-8, plan S8). Pacote quente: não aloca.
    /// </summary>
    [InPacket(PacketIds.SKILL_NO_DAMAGE, Size)]
    public readonly struct SKILL_NO_DAMAGE
    {
        public const int Size = 17;

        public readonly ushort SkillId;
        /// <summary>Nível da skill; a quantidade curada nas skills de cura (S8).</summary>
        public readonly int Level;
        public readonly uint TargetId;
        public readonly uint SourceId;
        /// <summary>1 sucesso (<c>int8</c> no Hercules).</summary>
        public readonly byte Result;

        public SKILL_NO_DAMAGE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            SkillId = r.ReadUInt16();
            Level = r.ReadInt32();
            TargetId = r.ReadUInt32();
            SourceId = r.ReadUInt32();
            Result = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
