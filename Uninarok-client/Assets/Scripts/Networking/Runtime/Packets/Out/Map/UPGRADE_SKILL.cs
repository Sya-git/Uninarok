using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para o servidor de mapa, 0x0112 (CZ_UPGRADE_SKILLLEVEL), 4 bytes. Sobe um nível de uma skill, gastando um ponto;
    /// o servidor responde <c>SKILL_LEVEL_UP</c> (0x010E) e reenvia <c>SKILL_LIST</c>. Só a janela dev de skills envia
    /// (SPEC-0015 FR-3, plan S15, D19).
    /// </summary>
    [OutPacket(PacketIds.UPGRADE_SKILL, Size)]
    public readonly struct UPGRADE_SKILL : IOutgoingPacket
    {
        public const int Size = 4;

        public readonly ushort SkillId;

        public UPGRADE_SKILL(ushort skillId)
        {
            SkillId = skillId;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.UPGRADE_SKILL);
            w.WriteUInt16(SkillId);
        }
    }
}
