using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x0229 (ZC_STATE_CHANGE), 15 bytes. Opções da unidade; o bit de camuflagem de EffectState esconde o NPC (SPEC-0028 plan 4.8).</summary>
    [InPacket(PacketIds.UNIT_STATE_CHANGE, Size)]
    public readonly struct UNIT_STATE_CHANGE
    {
        public const int Size = 15;

        public readonly uint UnitId;
        /// <summary>Não usado.</summary>
        public readonly ushort BodyState;
        /// <summary>Não usado.</summary>
        public readonly ushort HealthState;
        /// <summary>Opções da unidade (OPTION_*).</summary>
        public readonly int EffectState;
        /// <summary>Não usado.</summary>
        public readonly byte Karma;

        public UNIT_STATE_CHANGE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            UnitId = r.ReadUInt32();
            BodyState = r.ReadUInt16();
            HealthState = r.ReadUInt16();
            EffectState = r.ReadInt32();
            Karma = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
