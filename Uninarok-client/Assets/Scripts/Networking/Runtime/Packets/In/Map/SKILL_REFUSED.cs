using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0110 (ZC_ACK_TOUSESKILL), 14 bytes. O servidor recusa um uso de skill do próprio
    /// personagem, com a causa (SPEC-0015 FR-9, plan S11).
    /// </summary>
    [InPacket(PacketIds.SKILL_REFUSED, Size)]
    public readonly struct SKILL_REFUSED
    {
        public const int Size = 14;

        public readonly ushort SkillId;
        public readonly int BType;
        /// <summary>Item que faltou (catalisador), quando a causa é essa.</summary>
        public readonly int ItemId;
        public readonly byte Flag;
        /// <summary><c>enum useskill_fail_cause</c>.</summary>
        public readonly byte Cause;

        public SKILL_REFUSED(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            SkillId = r.ReadUInt16();
            BType = r.ReadInt32();
            ItemId = r.ReadInt32();
            Flag = r.ReadByte();
            Cause = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
