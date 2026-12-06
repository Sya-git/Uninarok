using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0120 (ZC_SKILL_DISAPPEAR), 6 bytes. Uma unidade de skill no chão some
    /// (SPEC-0015 FR-11, plan S10). Pacote quente: não aloca.
    /// </summary>
    [InPacket(PacketIds.SKILL_UNIT_REMOVE, Size)]
    public readonly struct SKILL_UNIT_REMOVE
    {
        public const int Size = 6;

        public readonly uint UnitId;

        public SKILL_UNIT_REMOVE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            UnitId = r.ReadUInt32();
            r.EnsureConsumed();
        }
    }
}
