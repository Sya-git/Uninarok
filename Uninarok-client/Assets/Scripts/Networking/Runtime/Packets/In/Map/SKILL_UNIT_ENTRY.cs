using System;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x09CA (struct <c>packet_skill_entry</c>), variável; o Hercules 20220406 sempre envia
    /// 23 bytes (payload de <see cref="PayloadSize"/>). Uma unidade de skill no chão aparece (SPEC-0015 FR-11, plan S10).
    /// Pacote quente: não aloca no caminho normal.
    /// </summary>
    /// <remarks>
    /// Outro comprimento gera um aviso (plan 4.1, D20): mais bytes decodificam o começo e ignoram o resto; menos bytes lançam
    /// <see cref="PacketFormatException"/> depois do aviso.
    /// </remarks>
    [InPacket(PacketIds.SKILL_UNIT_ENTRY, Size)]
    public readonly struct SKILL_UNIT_ENTRY
    {
        public const int Size = -1;
        /// <summary>Payload que o Hercules 20220406 envia (23 bytes menos ID e comprimento).</summary>
        public const int PayloadSize = 19;

        public readonly uint UnitId;
        public readonly uint CreatorId;
        public readonly short X;
        public readonly short Y;
        /// <summary>Tipo da unidade (<c>UNT_*</c>).</summary>
        public readonly int Job;
        /// <summary>Raio em células.</summary>
        public readonly sbyte Radius;
        public readonly byte IsVisible;
        public readonly byte Level;

        public SKILL_UNIT_ENTRY(ReadOnlySpan<byte> payload)
        {
            if (payload.Length != PayloadSize)
                NetLog.Warn($"SKILL_UNIT_ENTRY payload of {payload.Length} byte(s), expected {PayloadSize}");
            var r = new PacketReader(payload);
            UnitId = r.ReadUInt32();
            CreatorId = r.ReadUInt32();
            X = r.ReadInt16();
            Y = r.ReadInt16();
            Job = r.ReadInt32();
            Radius = (sbyte)r.ReadByte();
            IsVisible = r.ReadByte();
            Level = r.ReadByte();
            r.Skip(r.Remaining);
        }
    }
}
