using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0147 (ZC_AUTORUN_SKILL), 39 bytes. Um item manda o cliente usar uma skill, como a
    /// lupa com a Identificar (SPEC-0026 FR-16, plan H7). SP, alcance, nome e o byte final são pulados.
    /// </summary>
    [InPacket(PacketIds.ITEM_SKILL, Size)]
    public readonly struct ITEM_SKILL
    {
        public const int Size = 39;

        public readonly ushort SkillId;
        /// <summary>Tipo de alvo (<c>inf</c> da skill; 4: no próprio personagem).</summary>
        public readonly uint Type;
        public readonly ushort Level;

        public ITEM_SKILL(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            SkillId = r.ReadUInt16();
            Type = r.ReadUInt32();
            Level = r.ReadUInt16();
            r.Skip(2 + 2 + 24 + 1); // sp, range, name, upFlag
            r.EnsureConsumed();
        }
    }
}
