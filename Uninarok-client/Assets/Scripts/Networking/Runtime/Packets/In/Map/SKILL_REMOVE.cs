using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para o cliente, 0x0441 (ZC_SKILLINFO_DELETE), 4 bytes. Uma skill sai da árvore (SPEC-0015 FR-1, plan S2).</summary>
    [InPacket(PacketIds.SKILL_REMOVE, Size)]
    public readonly struct SKILL_REMOVE
    {
        public const int Size = 4;

        public readonly ushort Id;

        public SKILL_REMOVE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Id = r.ReadUInt16();
            r.EnsureConsumed();
        }
    }
}
