using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x01DE (ZC_NOTIFY_SKILL), 33 bytes. Dano de skill numa unidade (SPEC-0015 FR-8, plan S7).
    /// O Hercules envia o tipo 6 (skill) como 8 (multi-hit); <c>0x0115</c> nunca é enviado. Pacote quente: não aloca.
    /// </summary>
    [InPacket(PacketIds.SKILL_DAMAGE, Size)]
    public readonly struct SKILL_DAMAGE
    {
        public const int Size = 33;

        public readonly ushort SkillId;
        public readonly uint SourceId;
        public readonly uint TargetId;
        /// <summary>Tick do servidor no início do golpe.</summary>
        public readonly uint Tick;
        public readonly int AttackMt;
        public readonly int AttackedMt;
        public readonly int Damage;
        public readonly short Level;
        /// <summary>Número de golpes.</summary>
        public readonly short Count;
        /// <summary><c>enum battle_dmg_type</c> (<c>int8</c> no Hercules; nunca negativo).</summary>
        public readonly byte Action;

        public SKILL_DAMAGE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            SkillId = r.ReadUInt16();
            SourceId = r.ReadUInt32();
            TargetId = r.ReadUInt32();
            Tick = r.ReadUInt32();
            AttackMt = r.ReadInt32();
            AttackedMt = r.ReadInt32();
            Damage = r.ReadInt32();
            Level = r.ReadInt16();
            Count = r.ReadInt16();
            Action = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
