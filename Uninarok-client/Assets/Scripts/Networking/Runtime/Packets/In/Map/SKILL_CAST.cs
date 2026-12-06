using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0B1A (ZC_USESKILL_ACK), 29 bytes. Uma unidade começa a conjurar uma skill, num alvo
    /// ou numa célula (SPEC-0015 FR-5, plan S5). Pacote quente: não aloca.
    /// </summary>
    [InPacket(PacketIds.SKILL_CAST, Size)]
    public readonly struct SKILL_CAST
    {
        public const int Size = 29;

        public readonly uint SourceId;
        /// <summary>0 numa skill de chão.</summary>
        public readonly uint TargetId;
        /// <summary>Célula alvo de uma skill de chão.</summary>
        public readonly ushort X;
        public readonly ushort Y;
        public readonly ushort SkillId;
        public readonly uint Element;
        /// <summary>Duração da conjuração em ms.</summary>
        public readonly uint DelayMs;
        public readonly byte Disposable;
        public readonly uint AttackMt;

        public SKILL_CAST(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            SourceId = r.ReadUInt32();
            TargetId = r.ReadUInt32();
            X = r.ReadUInt16();
            Y = r.ReadUInt16();
            SkillId = r.ReadUInt16();
            Element = r.ReadUInt32();
            DelayMs = r.ReadUInt32();
            Disposable = r.ReadByte();
            AttackMt = r.ReadUInt32();
            r.EnsureConsumed();
        }
    }
}
