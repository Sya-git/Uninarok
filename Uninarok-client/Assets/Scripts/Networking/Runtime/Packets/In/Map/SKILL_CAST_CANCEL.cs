using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para o cliente, 0x01B9 (ZC_DISPEL), 6 bytes. Uma unidade interrompe a conjuração (SPEC-0015 FR-6, plan S6).</summary>
    [InPacket(PacketIds.SKILL_CAST_CANCEL, Size)]
    public readonly struct SKILL_CAST_CANCEL
    {
        public const int Size = 6;

        public readonly uint UnitId;

        public SKILL_CAST_CANCEL(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            UnitId = r.ReadUInt32();
            r.EnsureConsumed();
        }
    }
}
